# How SYT.NPKTools is put together

The library answers one question — *what do I weigh out to hit this nutrient profile in this much
water?* — and everything in it is either part of answering that or part of telling you whether to trust
the answer.

This document is the map. For what the pieces do, the XML documentation on each public type is the
authority and ships in the package for IntelliSense; for how to use them, see [the guide](guide.md).

## The shape of it

Three packages. The second exists so the first can have no dependencies at all, and the third is the calculator for
other people's pages.

```mermaid
graph LR
    subgraph shipped["shipped packages"]
        core["SYT.NPKTools<br/><i>no dependencies</i>"]
        di["SYT.NPKTools.DependencyInjection<br/><i>Microsoft.Extensions.DependencyInjection.Abstractions</i>"]
        ui["SYT.NPKTools.Blazor<br/><i>the calculator's components</i>"]
    end
    app["web/SYT.NPKTools.Calculator<br/><i>Blazor WebAssembly</i>"]
    yours["your application"]

    di --> core
    ui --> core
    app --> ui
    yours --> core
    yours -.optional.-> di
    yours -.optional.-> ui
```

`SYT.NPKTools` referencing nothing is the constraint that makes everything else possible: it is why the
whole optimizer runs in a browser tab with no server, and why the calculator is a static site. The
dependency-injection helpers are separate for exactly that reason — a consumer who wants
`AddNpkTools()` takes the second package, and one who does not takes nothing.

## The pipeline

A recipe is produced in six steps. The calculator app runs all of them whenever an input is committed —
the fields use `@onchange`, so on blur or Enter rather than on every keystroke — and a library caller can
stop after any of them.

```mermaid
flowchart TD
    text["<b>1. A target</b><br/>N=150 P=50 K=210 L=100"]
    parse["IPpmTargetParser<br/>→ PpmTarget"]
    water["<b>2. The source water</b><br/>WaterProfile"]
    adjust["target.AdjustFor(water)<br/>→ WaterAdjustedTarget<br/>+ Excesses"]
    acid["<b>3. Acid, if any</b><br/>AcidDose.Calculate<br/>→ AcidPlan"]
    shelf["<b>4. The shelf</b><br/>NpkTools.CreateBundleRepository(salts)"]
    solve["<b>5. The search</b><br/>IFertilizerOptimizationService<br/>.FindMacroSolutions<br/>→ Solutions"]
    judge["<b>6. Judgement</b><br/>IPpmCalculationService,<br/>NutrientRatios, IonBalance,<br/>ConductivityEstimate"]
    conc["AsConcentrate(litres)<br/>→ ConcentratePlan<br/>tanks A and B + warnings"]

    text --> parse --> adjust
    water --> adjust
    acid --> adjust
    shelf --> solve
    adjust --> solve
    solve --> judge --> conc
```

**Step 2 is the one other calculators skip.** Whatever the water already supplies is subtracted from the
target before the optimizer ever sees it, and anything the water oversupplies is reported as an
`Excess` rather than silently ignored — fertilizer only adds, so no recipe can bring calcium down once
the water has 160 ppm of it. Saying so is the useful behaviour.

The calculator takes a shorter road through the middle: it hands the target, the water, the acid and the shelf to
[`RecipeFinder`](#the-closest-recipe), which does steps 2 and 5 at once.

**Step 3 folds into step 2 on purpose.** An acid's nitrogen, phosphorus or sulfur is in the reservoir
exactly as the water's is, so the acid is added to the water profile the recipe is solved against and
reported in the tank contents. Getting this wrong understates the tank by the whole dose, which is how
it was caught: a target of 150 ppm N reported 121.

## Inside the search

`FindMacroSolutions` is not one linear program. It is one per *bundle* — a subset of the shelf — and the
bundles are generated from what you ticked.

```mermaid
flowchart LR
    shelf["the ticked salts"] --> gen["bundle generation<br/>the whole shelf, then the shelf<br/>minus each salt in turn"]
    gen --> lp["for each bundle:<br/>OptimizationProblem"]
    lp --> map["the mapper"]
    map --> solver["IOptimizationProblemSolver<br/><i>SimplexOptimizationSolver</i>"]
    solver --> weights["weights, or nothing"]
    weights --> dedupe["distinct recipes<br/>→ Solutions"]
```

Three consequences worth knowing before changing anything here:

- **Coverage is reported, not enforced.** `UncoveredElements` names what nothing on the shelf supplies,
  and it is shown when no recipe was found — but it is advisory. No filter disqualifies a bundle for
  missing an element, and a two-salt shelf does solve a target that does not mention the others. What makes
  a small shelf fail is that `RangeFactor` defaults to 1 — the tightest it goes — which turns every element
  the target names into an exact equality: the mix is over-constrained rather than disqualified. *Lower* the
  factor, which `IFertilizerOptimizer.Optimize` takes, and shelves that "cannot" solve begin to. Sulfur the target never mentions is unconstrained; any other
  macronutrient, and chloride, is then pinned to zero, the same as when you set it to zero.
- **Bundles are not combinations.** The generator takes the whole shelf, then the shelf minus each salt in
  turn, capped by `MaxBundles`. That is `n + 1` linear programs for `n` salts, not `2ⁿ` — which is why the
  search is fast enough to run on every edit, and why it is not exhaustive. Salts of exactly the same
  composition count as one here: they are held out together, one is solved for, and the rest are reported as
  `Solution.Substitutes`.
- **The default solver is fully managed.** `SimplexOptimizationSolver` is why this runs in WebAssembly.
  `IOptimizationProblemSolver` is a seam: the differential tests substitute OR-Tools and check the two
  agree, which is how the managed one earns trust.
- **The search can take a noticeable time**, because it is a linear program per bundle. Every
  `Find…` method takes a `CancellationToken`.

### From a target to a linear program

Three components in a pipeline:

- **Mapper** turns the nutrient target and the available fertilizers into a linear program —
  variables, constraints and an objective — and turns the solver's answer back into concrete
  fertilizer weights.
- **Solver** minimises the objective subject to the constraints: the cost when every salt has a price, the weight
  otherwise.
- **Adapter** drives the two and is what `IFertilizerOptimizer` exposes. It and the mapper are not public:
  `NpkTools.CreateOptimizer(solver)` puts them together.

Each element is constrained to `target ± target × (1 − p)`, where `p` is the **smaller** of that
element's precision setting and the global `RangeFactorSettings`. The looser of the two therefore
decides, and raising `RangeFactorSettings` tightens the search rather than widening it. At the default
of `1`, an element with a precision of `1` becomes an exact equality; an element with a precision of
`0` is left unconstrained entirely.

### The preset catalogue

- 17 macronutrient fertilizers combined into 18 bundles.
- 17 micronutrient fertilizers in four sets: basic, sulfate, nitrate and chelated.
- Each bundle is solved once. Duplicate results are collapsed.

Bundles are built lazily and cached, so the repository is registered as a singleton.

Five more salts are in the catalogue but not in those bundles, so the presets give the recipes they always
gave: greenhouse calcium nitrate (15.5% N, 19% Ca), phosphoric acid at 75% and 85%, Fe-DTPA and Fe-EDDHA.
`new FertilizerCollectionBuilder().All().Build()` returns all 39; pick your shelf from it.

> **Two calcium nitrates.** The bags growers buy are a double salt with 15.5% N and 19% Ca
> (`CalciumNitrateGreenhouse()`). The pure tetrahydrate has 11.9% N and 17% Ca
> (`CalciumNitrateTetrahydrate()`), and it is the one the preset bundles use. Weighing the bag out by a recipe
> for the pure salt puts nearly a third too much of its nitrogen in the tank.

### The solver

`SimplexOptimizationSolver` is a two-phase primal simplex using Bland's rule, on a dense tableau. It
is validated against Google OR-Tools' GLOP, which the repository keeps as a test-only oracle rather
than shipping: 60 equivalence tests plus differential testing over 17,760 problems generated by the
mapper, in which the two never disagreed — worst constraint violation 1.4e-14, worst relative cost gap
5.8e-16.

At this problem size the managed solver is also the faster of the two, because GLOP's per-solve setup
dominates. Measured on a full macro-plus-micro search when it was 40 problems, not the 22 it is now:

| Solver | Full search | Allocated |
| --- | --- | --- |
| Managed simplex | **0.67 ms** | 939 KB |
| OR-Tools GLOP | 3.67 ms | 913 KB |

Reproduce with `dotnet run -c Release --project benchmarks/SYT.NPKTools.Benchmarks`.

**It is not a general-purpose LP solver.** There is no scaling, equilibration or iterative refinement,
and the pivoting tolerance is absolute. Differential testing puts the safe band at roughly **1e-6 to
1e5** in coefficient and right-hand-side magnitude, where agreement with GLOP is exact; this library's
own problems — nutrient percentages and ppm/10 right-hand sides — sit comfortably inside it.

Outside that band it can stop at a suboptimal vertex or report no solution where one exists. This does
*not* require an ill-conditioned problem: because the tolerance is absolute, a perfectly conditioned
problem that is merely uniformly large fails too — at a scale of 1e9 a genuine improving direction can
have a reduced cost below the tolerance and be mistaken for optimality. Every answer is verified against
the original constraints before being returned, to a relative tolerance of 1e-6, so a returned mix
satisfies its constraints to about six significant digits; the failure mode is a missed or suboptimal
solution rather than a badly violated one.

If you need robustness across arbitrary scaling, `IOptimizationProblemSolver` is public — pass your own
implementation and it is used for every solve:

```csharp
IFertilizerOptimizationService service = NpkTools.CreateOptimizationService(new MyGlopSolver());
```

An explicit argument rather than a registration order, so it cannot be silently ineffective. The
repository's oracle at `tests/SYT.NPKTools.OrToolsOracle` is a complete worked example, backed by GLOP.

## The closest recipe

`RecipeFinder` is the search that replaces the one above, and the one the calculator uses. It differs in three ways. Macro and micro are one problem, so a complete feed takes part with everything in it. The target is
something to get close to rather than a set of equalities, so a short shelf gives an approximate recipe and not
"no recipe". And it solves four linear programs in a row, not one per bundle, each constrained to keep what the
ones before it achieved: the largest miss among N, P, K, Ca and Mg; the sum of the misses; sulfur; the weight.

`RecipeLimits` are in front of those. The shares of ammonium and chloride are constraints in every one of the programs, so
no step can trade them away. The salts of micronutrients, mixes included, are dosed by a program of their own, which
sees no other salt and nothing but the misses of micronutrients. What it arrives at is their ceiling, and one more
program sees that it is met before N, P, K, Ca and Mg are looked at: the nitrogen in copper nitrate used to
decide its dose, which came out as 44 ppm of copper or none at all, depending on whether nitrogen was short or
over, and the calcium in a mix of trace elements did the same. What a complete feed turns out to bring of the same
micronutrients is taken off, and all of it is run again until that no longer changes, five times at most. A
micronutrient that nobody asked for counts in the sum of misses by what it is over its limit.

The largest miss comes first because the sum alone is happy to put all of it on one element: with four bags, 22 %
too much nitrogen where 8.8 % each on four elements is possible. What the shelf cannot mend is left out of that
first step, since a large miss there would let every other element miss by as much: an element nothing carries, one
the water is already over on, and one carried only as a trace. Each of the five is solved for alone to find the
last kind, unless the five together already do well enough. With 4-18-38 and no magnesium sulfate, letting
its 0.3 % of magnesium count took 122.6 g of feed instead of 65.0 and nearly doubled phosphorus and potassium.

Misses are solved for in thousandths of a target, because the managed solver's tolerances are absolute.
`RecipeFinderEquivalenceTests` compares every step with OR-Tools on 360 real problems and 500 random ones.

## Namespaces, and what lives where

| Namespace | What it holds |
|---|---|
| `SYT.NPKTools` | `NpkTools` — the static factory for everything but `RecipeFinder` — plus `Solution`, `Solutions`, the curated catalogue, the bundle repositories and both service interfaces |
| `SYT.NPKTools.Nutrients` | the domain: `Ppm`, `PpmTarget`, `WaterProfile`, `Acid`, `AcidDose`, `ElementGroups`, `NutrientRatios`, `IonBalance`, conductivity |
| `SYT.NPKTools.Fertilizers` | what a salt is: `Fertilizer`, `FertilizerBuilder`, `ChemicalFormula`, `FormulaComposition` |
| `SYT.NPKTools.Catalog` | fertilizers by their labels: `FertilizerDefinition`, its checks, and `FertilizerCatalog`, which reads and writes [the file](fertilizer-format.md) |
| `SYT.NPKTools.Recipes` | `RecipeFinder`, its request, its result and `RecipeLimits` |
| `SYT.NPKTools.Optimization` | the search: contracts, the simplex solver, settings |
| `SYT.NPKTools.Concentrates` | A/B tanks, solubility, saturation, `ConcentratePlan` and its warnings |
| `SYT.NPKTools.Internal` | not public API; do not reach into it |

**Folder names are not namespaces here.** The files under `Presets/` and `Optimization/Contracts/`
declare `namespace SYT.NPKTools` and `namespace SYT.NPKTools.Optimization`; a `<see cref="..."/>` written
from the folder path will not compile.

Six public interfaces: `IPpmTargetParser`, `IPpmCalculationService`, `IFertilizerOptimizer`,
`IFertilizerOptimizationService`, `IFertilizerBundleRepository` and `IOptimizationProblemSolver`. `NpkTools` makes all
of them but the last, which it takes. The classes behind them are public only where somebody has to name one:
`SimplexOptimizationSolver`, `CustomFertilizerBundleRepository` and `FertilizerOptimizationService`.

**What is public is kept.** `dotnet pack` compares the library with its last release and fails on a break, in CI on every
change. [CONTRIBUTING.md](../CONTRIBUTING.md#changing-the-public-api) says what to do about one.

## Two design rules that explain most of the code

**A value object rather than a `double`.** `Ppm`, `Weight`, `Liters`, `Percent` and the rest exist so
that a number cannot arrive in the wrong slot. This is verbose and it is the point: the failure it
prevents — grams where litres were meant — produces a plausible recipe rather than an exception.

**A figure that comes from the physical world carries its provenance.** The EC model is checked against
certified KCl conductivity standards and published greenhouse solutions, the solubility table against
published handbook values, the atomic masses against IUPAC. Where a figure could not be sourced, the code
says so and the app reports it as unknown — `ConcentratePlan.UnknownSolubility` exists because "no
published figure" is different from "fine", and a ceiling computed without it may be lower than it looks.

## The browser app

`web/SYT.NPKTools.Calculator` is a reference application as much as a product: it demonstrates that the
library runs client-side with no backend at all.

That is why the default solver is a managed simplex rather than Google OR-Tools. OR-Tools ships native
binaries only for linux-x64/arm64, osx-x64/arm64 and win-x64 — there is no `browser-wasm` build — so
anything depending on it is server-only. The problem is small enough that this costs nothing: a
macronutrient bundle is at most 16 variables and 7 range constraints, and a full preset search is 22
such problems.

The library's own contribution to a download is **345 KB, or about 129 KB gzipped**, and the interface's 516 and 178 KB. Everything
else is the .NET runtime and Blazor. [The site](site.md#how-long-it-takes-to-start) has the whole of it, and how long it takes to start.

The site itself is a shell: `Program.cs`, the header, the footer, the pages around the calculator, the legal page, the 404 page
and `Embed/`, which is the calculator [in a frame on other people's pages](embed.md).
Everything else — the panels, the model, the translations, the stylesheet and `storage.js` — is the Razor
class library `src/SYT.NPKTools.Blazor`, whose static files are served under `_content/SYT.NPKTools.Blazor/`.
That library is also the package `SYT.NPKTools.Blazor`, with a version of its own: a tag `blazor-v…` releases it, and `v…`
the other two. It stays a preview when they are 1.0.

```mermaid
flowchart TD
    home["NpkCalculator.razor, NpkFertilizers.razor<br/><i>compose, do not calculate</i>"]
    model["CalculatorModel<br/><i>one per calculator: the whole state</i>"]
    lib["SYT.NPKTools"]
    panels["WaterPanel, AcidPanel, SaltPicker,<br/>StoragePanel, RecipeCard, FertilizerForm"]
    state["CalculatorState<br/><i>URL fragment · localStorage · JSON file</i>"]
    t["Translations<br/><i>eight embedded resource files</i>"]

    home --> model
    panels --> model
    model --> lib
    model <--> state
    panels --> t
    home --> t
    model -. Changed .-> panels
    t -. Changed .-> panels
```

The model adds three things to what the search returns. It tries every usual salt that is not ticked, one at a time,
to name the bag worth buying, which is why an approximate recipe costs up to a dozen searches. `StockBottle` sorts
out what is too little to weigh. And `RecipeView` names the nutrients the solution has none of.

The two dotted edges are not decoration. **Blazor does not re-render a child component whose parameters
have not changed**, and every panel takes one parameter — a callback to the same method on the page,
equal on every pass. So the model and the translation store each raise an event.
`WaterPanel`, `AcidPanel`, `SaltPicker` and `StoragePanel` listen to both, because they display computed
results; `RecipeCard` and `FertilizerForm` listen for the language only, since their content arrives as
parameters or is local to the form. Without the first, the acidification card never appeared at all; without the second, a
language change redrew the header and nothing else. Both shipped broken before they were measured.

`NpkCalculator` creates its model and its translations and hands them down as cascading values, together with a prefix
for the ids of its fields. They were services once, which made them one for the whole application.

On the site a setup travels three ways, each answering a different question: the URL
fragment moves it to another device, `localStorage` survives closing the tab, and a JSON file
survives clearing site data. There is no server, so there is nothing else it could be.

### The calculator on another page

[The calculator on your page](your-page.md) has the steps, for pages without Blazor too, and [`samples/`](../samples/README.md)
complete applications. This is the reference of the components.

```razor
@using SYT.NPKTools.Blazor

<link rel="stylesheet" href="_content/SYT.NPKTools.Blazor/npktools.css" />
<NpkCalculator Language="de" InitialState="_saved" StateChanged="Save" RecipeChanged="Show" />
```

There is nothing to register, and there can be several on one page. In a Blazor Web App the page chooses the render mode.
`StateChanged` and `RecipeChanged` need the page itself to be interactive: Blazor does not pass a callback from a static page
to an interactive component.

| Parameter | Unless set | What it does |
|---|---|---|
| `Language` | the language the page is rendered in (`CultureInfo.CurrentUICulture`), else English | One of the eight, as `de` or `de-AT`. It never changes the culture of the application. |
| `InitialState` | the starter example | What to open with. Read once. |
| `Catalog` | the 39 salts of the library | The fertilizers to choose from, see [below](#fertilizers-of-your-own). Read once. |
| `StateChanged` | | The whole setup after every edit, to store where you like. Not raised by opening a link. |
| `RecipeChanged` | | The recipe after every calculation, and **null when there is none**. Take the old one off the page then. |
| `StorageKey` | nothing is stored | Keeps the setup in the browser's local storage under this key, and the visitor's own fertilizers [beside it](#the-visitors-own-fertilizers). Read once. |
| `SyncUrl` | the address is left alone | Keeps the setup after the `#`. The path and the query stay. For one calculator on a page. Read once. |
| `Sections` | all | Leaves out the water, the acid or the concentrate. Water or acid that is in use is shown all the same. |
| `Class` | | CSS classes for the element around it. |

What there is depends on how the page is rendered:

| Render mode | `<NpkCalculator>` | `<NpkRecipe>` |
|---|---|---|
| `InteractiveServer`, `InteractiveWebAssembly`, `InteractiveAuto` | Everything | The recipe |
| The same, prerendered and not connected yet | Everything, with the fields switched off: an edit made then would be lost | The recipe |
| None: static rendering | The recipe for `InitialState`, the dose of acid if there is one, and a note to add `@rendermode` | The recipe |

`<NpkRecipe Recipe="_recipe" />` is a recipe by itself, for a page that has worked one out with `RecipeFinder` or got it from
`RecipeChanged`. Null shows nothing. It has `Language` and `Class` as above and needs no JavaScript. Nobody can see there what
water the recipe is for, so it says so, from what is in the tank and not from the salts. What it cannot know is which acid
that was: put the dose on the page yourself. It takes the scales to show a tenth of a gram, and leaves out the concentrate.

With `SyncUrl` a link pasted into the open page opens there. A link on the page itself that changes only the `#` does not:
Blazor follows it and tells nobody. Give it `data-enhance-nav="false"`, or navigate with `forceLoad: true`, and the browser
follows it instead.

Numbers have a decimal point whatever the culture of the application. The words "everything stays on this device" are shown
only in WebAssembly, and only if the page does not listen to the calculator: otherwise nobody here can promise it.

### The visitor's own fertilizers

What somebody types in from a bag is a `FertilizerDefinition` with the figures as they are printed. They can do it in the
calculator, or on a page of its own:

```razor
<NpkFertilizers StorageKey="my-app.setup" />
```

With the `StorageKey` of the calculator, what is added or ticked there is on its shelf. The page adds, changes, copies and
deletes with undo, searches, and writes and reads the [fertilizer file](fertilizer-format.md). It needs an interactive render
mode. `Language`, `Class` and `Catalog` are as above; give it the same `Catalog` as the calculator.

| Key in local storage | What is there |
|---|---|
| `{StorageKey}` | The setup, as before |
| `{StorageKey}.fertilizers` | The visitor's own fertilizers, as the file they can download. "Forget" leaves it alone |
| `{StorageKey}.backup` | The setup as it was, if it was written before there was a list, or could not be read |
| `{StorageKey}.fertilizers.backup` | A list that could not be read |
| `{StorageKey}.fertilizers.file` | What the last downloaded file had in it, to know when to remind of the next |

The two copies are made before anything is written over what they are copies of. If the browser has no room for a copy,
nothing is written, and the page says that it did not save. "Forget" first writes to the list what only the setup has, and
forgets nothing if it cannot.

A link carries the ticked fertilizers of one's own, and a recipe file all of them. Opening either never replaces what the
visitor has: a fertilizer that is not on their list yet joins it, with a number after the name if theirs has the same one.
Only a fertilizer file opened on this page can replace one, after saying which.

### Fertilizers of your own

A shop wants the calculator to offer what it sells. `Catalog` takes a list of `FertilizerDefinition`, put together in code or
read from a [file](fertilizer-format.md):

```razor
@using SYT.NPKTools.Blazor
@using SYT.NPKTools.Catalog

<NpkCalculator Catalog="_salts" />

@code {
    private readonly FertilizerDefinition[] _salts =
    [
        .. FertilizerCatalog.BuiltIn,   // leave this out to offer only your own
        new()
        {
            Id = "shop-calcium-nitrate",
            Name = "Shop calcium nitrate",
            Label =
            [
                new("N-NO3", LabelBasis.Element, 14.4),
                new("N-NH4", LabelBasis.Element, 1.1),
                new("Ca", LabelBasis.Oxide, 26.5),
            ],
        },
    ];
}
```

- **The list takes the place of the built-in salts.** Visitors can still add their own on top.
- **It is read once**, when the calculator appears. If it has to be loaded, wait: `@if (_salts is not null)`.
- **An error in it is an `ArgumentException`**, and there is no calculator. Ask `FertilizerCatalog.Check` first if somebody
  else writes the list. Read its warnings too: they find an oxide typed in as an element.
- **What is ticked at first**: of the built-in salts the same ones as always, of yours all but those with urea or with 3% of
  chloride or more. The hint about what to buy keeps to the same salts.
- **An `Id` is for good.** Links and saved setups have it in them. Drop a fertilizer, and a link with it opens without it and
  says so. Give its id to another composition, and old recipes change without a word.
- **Names are shown as you write them**, in every language. Built-in salts under their own names are translated.
- **Without `SolubilityGPerL`** the calculator says it could not check the concentrate for that fertilizer.
- **Make it an array**, as here, if the page is static and only the calculator interactive. Blazor hands the list over as JSON
  and cannot read it back into the type that `[.. a, .. b]` makes for an `IReadOnlyList`.
- 200 fertilizers are the most, and with that many the calculation takes several times as long as with the built-in ones.

### How it looks there

The stylesheet has rules for the calculator only, so it can load before or after the page's own. The page's rules for
buttons, tables or headings stop at the calculator, and so do its font and letter spacing. A rule of the page that is more
specific than ours still gets in, such as `#content button { … }`, anything `!important`, or the colour Pico gives an open
`<summary>`.

- **Width.** The layout follows the width of the calculator, not of the window. From 960 px the recipe stands beside the
  fields, below that everything is in one column. In a box that is as wide as what is in it, such as a `<dialog>`, a float
  or Bootstrap's `.col-auto`, it is one column of 300 px: give the box a width of its own, `dialog { width: 90vw; }`.
- **Light or dark** follows the CSS property `color-scheme` where the calculator stands. A page that never sets it gets a
  light calculator, whatever the visitor's system prefers. Bootstrap sets it with `data-bs-theme="dark"`. If your page has a
  dark theme and does not set it, say so: `.my-dark-theme .npk { color-scheme: dark; }`. On paper it is always light.
- **Variables.** Set them on `.npk`. On `:root` they do nothing, because the calculator has values of its own.

```css
.npk { --npk-brand: #1E40AF; --npk-on-brand: #FFFFFF; --npk-radius: 8px; }
```

| Variable | Unless set | What it colours |
|---|---|---|
| `--npk-brand`, `--npk-on-brand` | orange, ink | Buttons, and the words on them. Change both together. |
| `--npk-link` | blue | Links, summaries and the focus ring |
| `--npk-surface`, `--npk-ink` | white, near black; the reverse when dark | The background and the words. `light-dark(#fff, #111)` gives one for each theme. |
| `--npk-radius` | `0px` | Corners |
| `--npk-font` | the system's | The typeface |

With the colours as they are, axe finds nothing against WCAG 2.2 AA in either theme. With your own, keep 4.5 to 1 between
words and what is behind them. Buttons are at least 24 px high, and 44 px where the pointer is a finger. The colours need a
browser from May 2024 or later (`light-dark()`); an older one shows the calculator without them.

## Where to read next

- [The guide](guide.md) — what each capability is for, with worked examples
- [CONTRIBUTING](../CONTRIBUTING.md) — the conventions, and how an interface change is verified
- [`docs/faq.md`](faq.md) — the questions the numbers raise
- [`docs/superpowers/glossary-hydroponics.md`](superpowers/glossary-hydroponics.md) — the terminology,
  per language, with sources and with the gaps marked
