# Changelog

All notable changes to this project are documented here.
This project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.0.0-rc.1] - 2026-12-31

**The release candidate of the library**, `SYT.NPKTools` and `SYT.NPKTools.DependencyInjection`. What is public now is what
1.0.0 will have, unless somebody finds a mistake, so this is the time to say that a name is wrong.

Coming from preview.5:

1. If your application has OR-Tools in it, read the next section first. It is about wrong weights.
2. Compile, and take the new names from the tables below.
3. If you call `AddPrice`, read what a missing price means now.

`docs/migrating.md` is for those who come from `NPKTools.*` 1.x.

### Fixed

- **Wrong weights from OR-Tools, without an error.** The example of a solver in `tests/SYT.NPKTools.OrToolsOracle` could return
  zeros instead of weights, or crash the application, when garbage was collected while it read the result. The more an
  application does at the same time, the likelier that is.
  - **You use the packages `SYT.NPKTools.*` as they are:** you are not affected. There is no OR-Tools in them, and nothing to do.
  - **You copied that example:** write `using` in front of `Solver solver = Solver.CreateSolver("GLOP");`, and work out again
    any recipe you kept from it.
  - **You use `NPKTools.Optimizer` 1.x:** it has the same code inside and will not be mended. `docs/migrating.md` is the way
    out. Until then, distrust a recipe with a salt missing or at zero.

### Breaking changes

- **A fertilizer without a price has none.** `Fertilizer.Price` was 1, which could not be told from a real price of 1, and is
  null now. `IFertilizerOptimizer` and the services on it look for the cheapest mix when every salt has a price, and for the
  lightest otherwise. Before, a salt nobody had priced competed at a price of 1. If you priced only some of the salts, price
  them all, or expect other recipes. `RecipeFinder` never looked at prices.
- **New names.** Litres are spelled one way, `Liter`, and the nitrogen of urea is an amide:

  | preview.5 | rc.1 |
  | --- | --- |
  | `AcidPlan.MilliequivalentsPerLitre`, `.Millilitres` | `MilliequivalentsPerLiter`, `Milliliters` |
  | `Acid.DensityGramsPerMillilitre`, `.EquivalentsPerLitre` | `DensityGramsPerMilliliter`, `EquivalentsPerLiter` |
  | `ConcentratePlan.MillilitresPerLiter` | `MillilitersPerLiter` |
  | `FertilizerNitrogen.Amine`, `NitrogenPpm.Amine`, `MolarProfile.Amine`, and the parameter `amine` | `Amide`, `amide` |
  | `PpmBuilder.AddAmine`, `WaterProfileBuilder.AddAmine` | `AddAmide` |
  | the parameters `alkalinityMilliequivalentsPerLitre` and `litres` of `AcidDose.Calculate`, `bicarbonateMeqPerLitre` of `EstimateConductivity`, `gramsPerLitreAt20C` of `SolubilityTable`, `densityGramsPerMillilitre` of `Acid` | the same with `Liter`. It matters if you write them out |

- **What nobody had to call is not public.**

  | preview.5 | rc.1 |
  | --- | --- |
  | `FertilizerOptimizationAdapter`, `OptimizationProblemMapper`, `IOptimizationProblemMapper` | `NpkTools.CreateOptimizer(solver)` |
  | `new PpmCalculationService()`, `new PpmTargetParser()` | `NpkTools.CreatePpmCalculator()`, `NpkTools.CreateTargetParser()` |
  | `new FertilizerBundleRepository()`, `FertilizerBundleGenerator` | `NpkTools.CreateBundleRepository()`, and with your salts in the brackets |
  | `FertilizerBundleGenerator.IsMicro(salt)` | `salt.IsMicro()` |
  | the constructors of `Fertilizer`, `Ppm`, `PpmTarget`, `WaterProfile` and `SolutionFinderSettings`, with up to twenty numbers in a row | their builders |
  | `new NutrientRatios(ppm)` | `ppm.Ratios()` |
  | `fertilizer with { CatalogueId = … }`, `target with { Unset = … }` | `FertilizerBuilder.AddCatalogueId`; `Unset` is what the parser or the builder was not told |

- **No record or builder can be derived from**, and the `…BuilderBase<T>` classes are gone.
- `ConductivityEstimate.FinishedSolutionFactor` and `ValidatedIonicStrength` are properties instead of constants, so a better
  figure reaches applications without compiling them again.

### Added

- **Fertilizers by their labels.** `FertilizerDefinition` takes the figures as they are printed, in elements or in oxides, and
  turns them into a `Fertilizer`. It says what cannot be right and what is worth a second look: an oxide typed in as an
  element, a total that includes the chelated part, a formula that gives another figure, urea, chloride.
- **A file for them**, JSON, version 1, in `docs/fertilizer-format.md`. `FertilizerCatalog.Read` checks all of it and never
  throws for a bad file; `Write` gives the same text for the same list. At most 200 KB and 200 fertilizers.
- `FertilizerCatalog.BuiltIn` is the built-in catalogue, 39 salts, in that form.

### Changed

- **A breaking change fails the build.** Every pack compares the API with the last release.
- The README is a page long. What was in it is in `docs/`: `guide.md` for the library, `migrating.md` for the move from
  NPKTools 1.x, and the rest in `architecture.md` and `site.md`.
- Every page that installs a package names the version, and a test holds it to the project files.
- The documentation was compared with the code again. If you relied on it: `FindMacroSolutions` holds an element that the target
  does not mention at zero, all but sulfur, and `RangeFactor` is for `IFertilizerOptimizer.Optimize` only. It said otherwise.

### Known issues

- **No recipe from this library has been mixed and measured.** The EC is compared with published solutions only: take it as
  give or take 10%, and do not add salt to reach it.
- **The older search, `FindMacroSolutions`, still picks urea**, because it weighs the least and has no limits. Use
  `RecipeFinder`, or leave urea out of the collection you pass.

## The site, up to 2026-12-31

What growers see at the calculator. None of it is in the library; the calculator's own changes are in the section after this one.

### Added

- **The calculator on any page, with two lines of HTML**, WordPress included: a finished recipe that is there at once, and the
  calculator when somebody presses the button. It takes on the language, the theme, a target and a list of fertilizers, and
  tells the page the recipe. `docs/embed.md` has all of it, and what will not change in `/npk/embed/v1/`.
- **The calculator in React**, Next.js included: one file to copy, `samples/react/NpkCalculator.tsx`, with the language, the
  theme, the target and the fertilizers as properties and the recipe in `onRecipe`.
- `docs/your-page.md` has the steps for every kind of page: HTML, React, Blazor Server, WebAssembly and static Blazor. Each has
  a sample that CI builds and uses.
- **The site says who runs it**, BezKordoniv OÜ, with links to the legal notice and the privacy policy at the foot of every page.
  A new page, <https://lab.mixsystems.net/npk/legal>, says in all eight languages what the browser keeps, how to delete it, what
  the calculator does not promise, and whose the brand names are.
- `docs/site.md` says how long the calculator takes to start on a phone: about 6 s on one like a Pixel 5 and 17 s on one like a
  Moto G Power 2022, both on fast 4G. Those are a computer slowed down to them, not phones.

### Changed

- **The calculator has a new address**, <https://lab.mixsystems.net/npk/>. Links to the old one open the same recipe there.
  Whoever has a recipe or fertilizers saved in the browser can download them at the old address, which says where to open
  the files at the new one.
- Fertilizers you have typed in before are on the new list by themselves, and weigh out what they did. The setup as it was
  before is copied first and stays in the browser. Links and files made before still open.
- Your own fertilizers outlive "Forget", somebody else's link and somebody else's recipe file. They used to be replaced.
- The runtime is kept by the browser for a year instead of ten minutes, a page such as `/npk/fertilizers` opens by itself
  instead of as an error, and the page may load nothing from any other site.

## [SYT.NPKTools.Blazor 1.0.0-preview.1] - 2026-12-31

The first version of the calculator as a package, with a version of its own. It needs `SYT.NPKTools` 1.0.0-rc.1, which NuGet
brings along. It is a preview: names can still change. The site has everything below too.

### Added

- **The calculator can stand on somebody else's Blazor page**, more than once and with nothing to register. Each
  `<NpkCalculator />` has its own setup and language, so on a server no two visitors share one. Its parameters:
  `Language`, `InitialState`, `Catalog`, `StateChanged`, `RecipeChanged`, `StorageKey`, `SyncUrl`, `Sections` and `Class`, all in
  `docs/architecture.md`. Unless asked to, it stores nothing and leaves the address alone.
- `<NpkCalculator Catalog="…" />` offers a list of your own instead of the 39 salts, which are
  `FertilizerCatalog.BuiltIn` to put on it as well.
- **A page for the visitor's own fertilizers.** Type a bag in the way it is printed, P₂O₅ and K₂O included, and see at once what
  that is in elements. Change it, copy it, delete it and take that back, tick what you have, search by name, brand or element.
  The list goes into a file and comes back from one, and the page reminds you to download it: a browser can lose it.
  `<NpkFertilizers StorageKey="…" />` puts it into your application. It shares the list with an `<NpkCalculator />` that has the
  same key.
- `<NpkRecipe Recipe="…" />` shows a finished recipe anywhere, static pages included, without JavaScript. It says which water
  the recipe is for.
- Three applications that use it, in `samples/`: Blazor Server, WebAssembly and a static page.
- On a page without a render mode `<NpkCalculator />` is a ready-made recipe with a note on how to get the calculator. While
  an interactive page is prerendered, the fields are switched off until they work, so nothing typed too early is lost.
- **Its styles stay its own.** The stylesheet has no rule for the page around the calculator, and the page's rules for
  buttons, tables and headings do not reach in. The layout follows the width of the calculator rather than of the window,
  the theme follows the page's `color-scheme`, and the colours, the corners and the font are `--npk-*` variables.
- A density, a brand and a source can be kept with a fertilizer. Recipes are still in grams, for a liquid too.

### Changed

- On a touch screen every button, field and summary is at least 44 px high. The one that removes a salt of your own was 28.
  With a mouse, checkboxes are 24 px instead of 20.
- The page says when the browser did not save the last change. It used to say nothing.
- The calculator translates the name of a built-in salt only when it is the library's own. Under another name it is shown
  as given.

### Fixed

- In an application with a decimal comma, such as a German one, fields with a fraction came up empty, and some figures had
  a comma. Every number has a dot now, whatever the culture of the application. The site was not affected.
- The setup in the address no longer replaces the path and the query of the page it is on.
- A screen reader now says which way of describing the water is chosen, and what the ✕ beside a salt of your own does.
- After a reload the language list shows the language of the page. It said "English" above a page in Russian.

## [1.0.0-preview.5] - 2026-12-29

**A new search.** `RecipeFinder` works out macro and micro together, says how close it comes and keeps to safety limits,
and the calculator is built on it. Coming from preview.4, read the entries marked **Breaking** first: some salts have new
names, `FindMacroSolutions` returns fewer recipes, and the EC of a finished solution reads 11% lower.

### Known issues

- **No recipe from this library has been mixed and measured.** The EC is compared with published solutions only: take it as
  give or take 10%, and do not add salt to reach it.
- **The older search, `FindMacroSolutions`, still picks urea**, because it weighs the least and has no limits. Use
  `RecipeFinder`, or leave urea out of the collection you pass.

### Added

- **Ready-made targets**: general purpose, Hoagland's solution 1, Steiner, and tomato on rock wool. Choose one above the
  target in the calculator, or take it from `TargetPreset`. Each comes out exactly from the salts ticked at the start in
  pure water, and says where it is from: Hoagland and tomato have a source, the other two are a guideline and say so.
- Real bags in the catalogue: greenhouse calcium nitrate (14.4% nitrate and 1.1% ammonium nitrogen, 19% Ca),
  phosphoric acid at 75% and 85%, Fe-DTPA 11.6% and Fe-EDDHA 6%. `FertilizerCollectionBuilder.All()` returns the
  whole catalogue, 39 salts. The preset bundles still search the same 34.
- `Fertilizer.CatalogueId`, a permanent id for every built-in salt, to store in a link or a file.
- `RecipeFinder` in `SYT.NPKTools.Recipes`: one search for macro and micro together, over the whole shelf and with
  the source water and the acid included. When the target is out of reach it returns the closest mix instead of
  nothing, and says how far off every element is, so a bag of complete feed counts with everything that is in it.
  It first makes the largest miss among N, P, K, Ca and Mg as small as it can, then the sum of the misses, then
  the distance to the sulfur target if there is one, then the weight. Every step is checked against OR-Tools.
  An element the shelf carries only as a trace, such as the 0.3 % of magnesium in a complete feed, does not steer
  that first step: chasing it would double the feed. It is named in `RecipeResult.OutOfReach` instead.
- `RecipeLimits`: what `RecipeFinder` does not do for a closer recipe. Ammonium and urea together stay within 10 % of
  the nitrogen and chloride within 35 ppm, water and acid included. The salt of a micronutrient takes part only if that
  micronutrient is in the target, and gives what the target asks: iron sulfate is not a source of sulfur, which could
  bring 113 ppm of iron, nor copper nitrate of nitrogen, which could bring 44 ppm of copper for a target of 0.05,
  or none. A mix of trace elements cannot meet each of them, so it is dosed for the smallest sum of their misses, and
  can bring more of one than asked, but not for the calcium or potassium in it. Above 5 ppm of iron, 2 of manganese, 2 of zinc, 0.2 of copper, 1 of boron or 0.15 of molybdenum there is a
  line in `Recipe.Warnings`, and in `RecipeResult.WaterWarnings` for the water alone. The sources are in
  `docs/api-reference.md`; those for manganese and molybdenum, and counting urea with ammonium, are guidelines.
- `AcidPlan.RemainingBicarbonate`: the bicarbonate the acid leaves in the water, to pass to `EstimateConductivity` for
  an acidified reservoir.
- `ConductivityEstimate.FinishedSolutionFactor`, see below.
- `PpmTarget.Unset` tells an element the target does not mention from one it wants at zero. The parser, the builder
  and `AdjustFor` keep it.

- The calculator has a new recipe card, and the answer comes first: one recipe, "Exact" or "Approximate: largest miss
  8.8%", and the others behind a button. On a phone the recipe stands above the list of salts.
  - It uses `RecipeFinder`, so micronutrients are in the recipe, a complete feed counts with everything in it, and a
    shelf that cannot meet the target gives the closest mix instead of "no recipe".
  - When the recipe is not exact, the page names the one bag that would help most: "Add one bag: Potassium Sulfate".
  - Every element of the solution is in the table, micronutrients included, with what came along marked "auto". Nitrogen
    is split into nitrate, ammonium and amide. The EC has its margin of 10% beside it.
  - Weights under a gram are in milligrams, and none that is there reads as zero. What your scales cannot show goes
    into stock bottles, a litre dosed at 1 mL per litre, with iron in a bottle of its own. Say how fine your scales are
    beside the volume; it is 0.1 g until then. From 1000 L there are no bottles, only a warning about what is too little
    to weigh. The concentrate says that it replaces the bottles, so nothing is dosed twice. The sources and the
    guidelines are in `docs/faq.md`.
  - A warning when an essential nutrient is missing altogether, and when there is more of one than plants stand.
  - An empty target field is "auto" and a zero keeps the element out. Links and files keep the difference; the ones
    written before never carried a zero and open as they did.
  - Salts have names in all eight languages, with the formula beside them.
  - **Print** prints the recipe without the fields.
- The page has a new look after mixsystems.net, with larger type, a colour for each element and a dark theme.

### Changed

- **Breaking: every recipe from `FindMacroSolutions` meets the sulfur target.** The search ran a second time without it and
  mixed those recipes in with the exact ones, up to 92% off. Now a target that names sulfur is met on sulfur too, so there
  are fewer recipes, and with a few salts of your own often none: leave sulfur out of the target, or use `RecipeFinder`. A
  target that does not name sulfur leaves it open. One that says `S=0` gets no sulfur, and often no
  recipe; it used to get some.
- The calculator opens with micronutrients in the target. The first recipe had no iron, manganese, zinc, copper, boron or
  molybdenum, and said so. A setup you saved keeps its target, so if yours has none, choose a ready-made one.
- The README starts with `RecipeFinder`.
- The calculator's interface moved from `web/` to a Razor class library, `src/SYT.NPKTools.Blazor`, and the site is a
  shell around it. Saved setups and links open as before. The library is not
  published yet.
- **Breaking:** `K()`, `Mgs()` and `Calc()` on `FertilizerCollectionBuilder` are `PotassiumNitrate()`,
  `MagnesiumSulfate()` and `CalciumChloride()`. `CalciumNitrate()` is `CalciumNitrateTetrahydrate()`, so that code
  meant for a bag stops compiling instead of overdosing nitrogen: the bag is `CalciumNitrateGreenhouse()`.
- **Breaking:** two salts have new names. "Calcium Nitrate Tetrahydrate" is "Calcium Nitrate, Pure Tetrahydrate
  (11.9% N, 17% Ca)", and "Phosphoric Acid" is "Phosphoric Acid 100%". The solubility table knows both.
- The four EDTA chelates carry their sodium, 5.5 to 10.8%, which the formula always had and the recipe did not
  show: about 0.8 ppm for 2 ppm of iron.
- The calculator opens with the greenhouse bag of calcium nitrate ticked instead of the pure salt. An untouched
  start screen is replaced; a setup you changed, and any link, keeps the pure salt.
- A link names its salts by id instead of by position, so it opens with the same salts whatever joins the
  catalogue. Links and files from every earlier version still open. A link that was cut short, or names a salt
  nobody knows, asks you to check the setup; it used to tick everything, urea included, and a cut inside your own
  salts went unnoticed.
- A salt of your own whose name the catalogue now uses is kept, with "(2)" after its name.
- **Breaking: the EC of a finished solution reads 11% lower, closer to a meter.** `ppm.EstimateConductivity()` now
  multiplies by 0.89, the figure that fits six greenhouse solutions published by Wageningen, and all six come within
  10%. So do 32 of 34 more solutions that had no part in choosing it. Only one of those forty is known to be a
  measurement, so take the EC as give or take 10%. The table and its limits are in `docs/guide.md`. For the EC
  of water call `water.EstimateConductivity()`: it and `WaterEstimator` are unchanged,
  `water.AsPpm().EstimateConductivity()` is not.
- **Breaking: `ConductivityEstimate.Correction` includes that factor**, so a typical feed has 0.81 where it had 0.91.
  `ValidatedIonicStrength` is 0.06 instead of 0.1, just past the strongest solution it was compared with, and
  `IsWithinValidatedRange` turns false from about 4 mS/cm.
- With an acid chosen, a recipe's EC in the calculator counts only the bicarbonate the acid leaves. It counted all of
  the water's.
- The calculator opens with six ordinary salts and one source of each micronutrient ticked, instead of all 34.
  Urea and potassium chloride stay in the list, unticked. The starting target no longer names sulfur. A saved
  start screen nobody had touched is replaced by the new one; a setup you changed, and any link, opens as it was.
- No acid is chosen for you. Until you pick the bottle you have, there is no dose. Nitric acid above 3% and
  sulfuric acid above 15% carry a note about the EU ban for private persons, and every dose says to pour the
  acid into the water, with goggles and gloves.
- "Acid added" on a recipe is called "Charge balance", which is what the figure is.
- The documentation no longer promises offline use, or an EC within a few percent of a meter.
- Switching the EC meter's scale converts the reading. It used to keep the digits, so 0.45 mS/cm became
  0.45 ppm and the water was read as almost pure. A converted reading is still yours: picking a water type
  does not replace it.
- Opening somebody's link no longer replaces the setup this browser remembers. The link's setup is shown
  under a notice and is saved only when you press **Keep this one**; **Back to mine** returns to yours.

### Fixed

- A link or file naming an acid this version does not know no longer turns into nitric acid 60%, or into the
  acid that was chosen before. The page asks which acid you have.
- A reload keeps the shelf. With a salt of your own in the setup, the link counted it into the catalogue
  size and then took itself for a link from a different version, so every salt came back ticked. Links
  with custom salts that were already shared open correctly now too.
- The **Link** button copies the setup on screen. It copied the address the page had been opened with,
  which on an ordinary visit is the bare address of the site with no setup in it.
- A shelf with nothing ticked comes back empty instead of fully ticked.
- A custom salt with `~` in its name survives the link. A space at the end of the name no longer unticks the
  salt after a reload.
- Clearing the reservoir volume asks for one. With acidification on it used to stop the app, and a reload
  in that state lost the whole target.
- A link carrying a number too large to hold (`1e999`) opens without that number. It was read as infinity, which
  cannot be saved, and the page stopped. Typed into a field or into the target it is refused as well.

## [1.0.0-preview.4] - 2026-12-27

**Safer answers.** Ordinary input no longer throws, a concentrate tank that would set as gypsum is caught, and
the calculator speaks eight languages. Coming from preview.3, read the entries marked **Breaking** first:
`FormulaProblem` replaces the `string` error, and `Optimize` returns an empty `Solution` when nothing is needed.

### Known issues

Each of these is planned before 1.0.0.

- **Urea can carry nitrogen without saying so.** The search minimises weight, and urea holds the most nitrogen
  per gram, so it is often picked. Plants in hydroponics take it up unreliably. Leave urea out of the
  collection you pass to the finder unless you want it.
- **Sulfur may miss its target.** The second pass of the search ignores sulfur, so some recipes are far from the
  sulfur you asked for. Compare the recipe's sulfur with the target before you use it.
- **The EC estimate reads high**, by about 12 % for a typical nutrient solution. Do not add salt to reach it.

### Added

- Source water can be described by a meter reading and an optional hardness drop test, not only by a
  full laboratory analysis. A preset supplies the proportions between ions and the estimator scales
  them until the computed conductivity matches the meter, so the figures are consistent with the
  reading rather than invented. GH and KH, when entered, are pinned as measurements and only what is
  left over is scaled. Readings that cannot describe the same water are reported as such.
- Four water shapes, including water softened by sodium exchange — high conductivity with the calcium
  gone, which a meter alone cannot tell apart from hard water and which no other calculator names.
- The acid needed to neutralise a water's alkalinity, from the carbonate equilibrium rather than a
  rule of thumb: at pH 5.8 that is about three quarters of the alkalinity, not all of it. The
  nitrogen, phosphorus or sulfur the acid carries is deducted from the target and reported in the
  tank, and an acid that would overshoot its own element's target says so and names one that fits.
- `WaterPreset`, `WaterEstimator`, `AcidDose`, `Acid` and `ElementGroups` in `SYT.NPKTools`, and
  `GeneralHardness` / `CarbonateHardness` on `WaterProfile`.
- Salts the catalogue does not carry can be added by the grower — by chemical formula, which derives
  the percentages, or by percentages for blends and chelates. They take part in the recipe search
  exactly as built-in salts do, classified macro or micro by composition rather than by a flag, and
  they travel in links and files. A formula that looks like a chelate is flagged: the ligand's
  nitrogen holds the metal rather than feeding the plant, and a formula cannot tell the two apart.
- `ChemicalFormula` and `FormulaComposition` in `SYT.NPKTools`.
- `Solution.Substitutes`: salts left out of a recipe because one in it has exactly the same composition and
  price, each with the weight that would replace it. The calculator names them beside the salt it used.
- `Solutions.NothingToAdd` tells "the water already covers this target" from "no mix reaches it". Both used to
  be an empty set, and the calculator answered the first by suggesting more salts. It speaks only for the
  elements that search covers, so when micronutrients are still short the calculator names them instead.
- Groundwork for translation: plural forms follow each language's own rules rather than English's,
  numbers accept a comma as a decimal point while still displaying a dot, and a picker offers eight
  languages — English, Russian, Ukrainian, Dutch, German, Spanish, Polish, Turkish. All eight show
  English text for now; the words come next. No ICU — the app is still built with
  `InvariantGlobalization=true`.

- **The interface speaks eight languages.** English, Russian, Ukrainian, Dutch, German, Spanish, Polish
  and Turkish, translated against a glossary that was checked term by term against primary sources —
  extension services, fertilizer registration certificates, national standards and labelling law — rather
  than word by word. Plural forms follow each language's own rules, so a Polish grower reads
  "21 przepisów" and not "21 przepis". Units stay Latin in all eight, which is a limitation the glossary
  records rather than a claim: Russian and Ukrainian markets write мкСм/см, and moving units out of the
  markup is a separate change.

### Changed

- The target is entered as a table, with macro and micro in separate cards. The string format is kept,
  collapsed, and is still what links and files carry — so a typo in it no longer destroys the target.
- Links carry the water and acid settings. Existing links keep working.

- `ConcentrateWarning` carries the two figures behind its message — `Actual` and `Allowed`: the grams
  per litre a salt needs against the grams per litre that dissolve, or how far past full a tank is.
  `Message` is unchanged. Both are optional parameters at the end of the record, so existing source
  keeps compiling; a caller recompiling against a new build is the intended path.
- **Breaking, `SYT.NPKTools`.** `ChemicalFormula.TryParse` and `FormulaComposition.TryCreate` report a
  `FormulaProblem` rather than a `string`: which failure it is, the offending character or symbol, and
  where it is. The English prose is still there as `FormulaProblem.Message`, for a developer reading a
  log. An application showing a refused formula to the person who typed it cannot write a sentence in
  their language from prose, and that notice reaches somebody who has just made a mistake.
- **Breaking, `SYT.NPKTools`.** `IFertilizerOptimizer.Optimize` and `OptimizationProblemMapper.CreateSolution`
  return an empty `Solution`, not null, when the target needs nothing added. Null from `Optimize` now only
  means that no mix reaches the target. The `Find…` methods still return no empty recipes.
- Formulas longer than 200 characters are refused (`FormulaProblemKind.TooLong`). The limit is a guideline: the
  longest formula in the catalogue is under forty.

- The EDTA chelates go in concentrate tank A by default, beside the calcium, rather than in B with the acid.
- Warnings about a concentrate say "probably": a published solubility moves with temperature and with what else
  is in the tank.
- **Breaking, `SYT.NPKTools`.** `AsConcentrate` refuses a tank larger than half the working volume, because two
  of them go into the same reservoir. It used to accept anything below the whole volume. The calculator says so
  beside the field.

### Security

- The calculator moves to Blazor 10.0.16, the first patch whose `Microsoft.Extensions.Validation` is not
  affected by [CVE-2026-136568](https://github.com/advisories/GHSA-rqwp-67g9-2w53), a denial of service
  in ASP.NET Core. The packages never depended on it: `SYT.NPKTools` still has no dependencies, and
  `SYT.NPKTools.DependencyInjection` still asks for
  `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.0 or later.

### Fixed

- A concentrate tank that will set as gypsum is no longer passed in silence. Calcium from any salt is checked
  against the sulfate and phosphate of every other salt in its tank; before, a salt carrying both calcium and
  phosphate was skipped, and the calculator's own first recipe has one. The check now goes by strength, so a
  weak mix is not flagged.
- The solubility entered for a salt of your own is used. It was stored and never read; it now travels in links
  too. Existing links keep working.
- Three solubility figures that raised false alarms: magnesium nitrate hexahydrate 1010 g/L (was 420), ferrous
  sulfate heptahydrate 468 (was 256, the anhydrous salt) and zinc sulfate monohydrate 545 (was 350).
- Two salts with the same composition and different names no longer stop the search with an exception. They give
  the recipes one of them gives, and the recipe without that salt is still offered.
- A number too long to read in a chemical formula is refused (`FormulaProblemKind.NumberTooLarge`) instead of
  escaping as an `OverflowException`. Counts that overflowed only when multiplied out were worse: they wrapped
  round without an error and gave wrong percentages.
- Changing the language now redraws the page, not just the header. Blazor skips a child component whose
  parameters have not changed, and a language change is not a parameter — the same mechanism that had
  kept the acidification card invisible. Every panel now listens for it. Found by measuring the rendered
  text in each language and noticing that all eight came out the same length.
- `acid.metric.strength` was called "Strength" and shows milliequivalents per litre, which is the
  alkalinity the dose neutralises rather than how strong the acid is. Three translators independently
  stumbled on it and picked three different wrong words; it is "Neutralised" now, in all eight languages.
- The oxide warning covers calcium and magnesium, not only phosphorus and potassium. Checking the
  terminology for the eight languages turned up that the convention is law rather than custom and that
  it reaches further than P₂O₅ and K₂O: Spanish, Polish and Turkish labelling rules all declare calcium
  and magnesium as CaO and MgO, Turkish adds Na₂O and SO₃, and Poland publishes the conversion factors
  in the same table as phosphorus and potassium. Divide CaO by 1.40, MgO by 1.66 and SO₃ by 2.5 — the
  note now says so, because a warning about half of a trap reads as permission for the other half.
- The acidification card now appears when the water has alkalinity to neutralise. It never did:
  Blazor does not re-render a child component whose parameters have not changed, and each panel takes
  one — a callback to the same method on the page, equal on every pass — so a panel redrew only when it
  handled the event itself. The card was drawn once at startup, on osmosis, where there is nothing to
  neutralise, and was never drawn again. The acid dose, the overshoot warning and the note about an
  open reservoir were all unreachable. The model now announces each recalculation and every panel
  listens, which also fixes a stale download link: the file offered was the setup as it stood when the
  page opened.

## [1.0.0-preview.3] - 2026-08-01

**The calculator, not just the solver.** Everything below turns a recipe into something a grower can act on:
the source water is accounted for, the mix can be judged rather than only computed, a person's own salts are
searched like the catalogue, and the result can be stored as an A/B concentrate that is checked for whether it
will physically dissolve.

Three of the numeric claims in this release are checkable against external authorities, and the tests check
them: the EC model against the certified KCl conductivity standards, the solubility figures against published
handbook values, and the physical constants against the IUPAC and CRC tables. Where a figure could not be
sourced with confidence it was left out and is reported as unchecked rather than assumed safe.

### Added

- **Source water is deducted from the target.** `WaterProfile` describes what the tap or well water
  already contains, and `target.AdjustFor(water)` returns the target the fertilizers actually have to
  meet.

  This is a correctness fix disguised as a feature. Whatever the water carries is added on top of
  everything the fertilizers contribute, so on an ordinary municipal analysis — Ca 45, Mg 15, S 20 — a
  mix calculated against the raw target overshoots calcium by **45%**, magnesium by 30% and sulfur by
  33%. Deducting first lands every element on target exactly. It is also the feature every serious
  competitor has and this library did not.

  The deduction happens ahead of the optimizer rather than inside it: the result is an ordinary
  `PpmTarget`, so the solver, mapper and bundles are untouched, and the arithmetic stays inspectable.
  `WaterProfile.Pure` is the all-zero profile for reverse osmosis and leaves a target unchanged, which
  is asserted as a regression guard for callers who do not use the feature.

  Where the water already oversupplies an element, that element is clamped to zero and reported in
  `WaterAdjustedTarget.Excesses` rather than silently truncated. Fertilizer only adds, so no mix can
  bring it down — the remedies are to raise the target or dilute the water, both outside the
  calculation. Hard water against a low calcium target is the everyday case.

  `WaterProfile` carries all 16 elements, symmetric with `PpmTarget`, and reuses the existing `*Ppm`
  value objects rather than introducing sixteen more. It has no water volume, because a water analysis
  is a concentration and holds regardless of how much is used.

- **Nutrient ratios and a per-fertilizer breakdown.** `ppm.Ratios()` returns the ratios a profile is
  actually judged by — NO₃:NH₄, N:K, K:Ca, Ca:Mg, K:Mg, N:S, N:P — and `solution.Breakdown(calculator)`
  attributes every element to the salt that supplied it.

  Absolute ppm figures say how strong a solution is; the ratios say what it will do. NO₃:NH₄ is the one
  worth watching most closely, because it predicts pH movement at the root rather than nutrition:
  ammonium uptake acidifies the root zone, nitrate uptake alkalizes it.

  A ratio whose denominator is zero is `null`, not zero and not infinity. A nitrate-only mix is the
  everyday case and reporting "0" or "∞" for its NO₃:NH₄ would be actively misleading.

  The breakdown answers what a bare recipe cannot: which salt is responsible for the sulfur nobody
  asked for. Every salt brings a counter-ion along with the nutrient you wanted, so an unrequested
  element is rarely a mistake — it is the price of the element next to it, and seeing which salt carries
  it is what makes a recipe adjustable. Contributions are measured through the same calculator as the
  whole mix, so the parts cannot drift from the total; a test asserts they sum.

  Together these close the standing complaint about comparable tools: that they compute a recipe but
  say nothing about whether it is a sensible one.

- **A source-water analysis reads its own alkalinity.** `water.AsPpm()` runs a `WaterProfile` through the
  solution analyses, and `water.EstimatedAlkalinity()` reports the bicarbonate its cation-anion gap implies.

  This fell out of the charge balance rather than being designed. A finished recipe's cations equal its
  anions; a water analysis's do not, and that is not an error in the analysis — bicarbonate is what balances
  real water, it is not a plant nutrient, and so it has nowhere to be entered. The gap left over is a
  measurement of it. On an ordinary municipal analysis (Ca 45, Mg 12, S 18, Na 20, Cl 25) the surplus is
  2.27 meq/L, which is 139 ppm of HCO₃⁻ or 114 as CaCO₃ — and also the acid needed per litre to neutralise
  the water, which is the number that decides whether hard water pushes root-zone pH up all season.

  The water's own EC comes with it, and is the quickest check that an analysis was typed in correctly:
  compare it against the meter reading the grower already has. The same tap water above reads 358 µS/cm.

  An estimate from what the analysis contains rather than a substitute for a measured alkalinity figure — it
  cannot distinguish bicarbonate from carbonate or from an ion nobody entered, and it clamps at zero, since
  negative alkalinity is not a thing.

- **The reservoir's profile, water included.** `salts.Plus(water)` composes a mix with its source water, and
  `EstimateConductivity` takes an optional bicarbonate term.

  Every analysis in this library describes the profile it is handed, so handing it a mix's own ppm silently
  answers a different question — what the salts would read in pure water. On a moderately hard supply the
  reservoir reads 2.21 mS/cm where the salts alone give 1.81, a 22% gap: two-thirds of it the water's
  nutrients, the rest its bicarbonate. Anyone comparing a meter against the salts-only figure would conclude
  their feed was weak and push it harder.

  `Plus` exists because composing the two by hand is error-prone in a specific way — it is a nutrient at a
  time, and forgetting that nitrogen has three forms drops the ammonium silently. That mistake was made
  while writing the documentation for the previous entry, so there is now a method and a test for it.

  Bicarbonate is an argument to `EstimateConductivity` rather than a field on `Ppm`, because HCO₃⁻ is not a
  plant nutrient and belongs in no nutrient profile — but it conducts, and in tap water it carries most of
  the negative charge. `water.EstimateConductivity()` fills it in from `EstimatedAlkalinity()`, which is
  defensible only for a water analysis: there the cation surplus is the alkalinity, whereas in a recipe the
  same gap is the salts' acid-base character. Without it the water alone reads 358 µS/cm against the ~454 a
  meter shows — a quarter low. Acidifying the reservoir removes some of that bicarbonate and some of the EC;
  that is not modelled.

- **EC estimation from the ions.** `ppm.EstimateConductivity()` predicts what a conductivity meter will
  read, and `AsTdsPpm(scale)` converts that to the "ppm" a TDS meter shows.

  Computed from each ion's molar conductivity rather than by scaling total dissolved solids by a fitted
  factor, which is the distinction that makes it worth having: a mole of sulfate conducts more than twice
  what a mole of dihydrogen phosphate does, so two solutions of identical ppm read differently and a single
  factor cannot know which it was given. The per-ion shares come out of the same calculation, so a caller can
  see that nitrate is usually about a third of the reading.

  Checked against the certified KCl conductivity standards at 25 °C — the reference solutions meters
  themselves are calibrated against. The estimate is **+0.1%** at 0.001 M and **+0.3%** at 0.01 M, which
  bracket the ionic strength of a real feed, and −3.9% at 0.1 M, ten times stronger than anything anyone
  grows in. A test asserts all three, including the last, so the boundary of usefulness is a fact in the
  suite rather than a claim in a comment.

  `IdealMicroSiemensPerCm` is the raw sum of limiting molar conductivities, exact at infinite dilution and
  increasingly high above it as ions interfere with each other. `MicroSiemensPerCm` applies a Kohlrausch-form
  correction, `Correction` exposes the factor used (≈0.91 for a normal feed) and `IonicStrength` the
  exactly-computable quantity that sets it. The single coefficient in that correction is anchored on the
  certified standards, not fitted to fertilizer recipes — which was the point of doing this ionically rather
  than by regression.

  Urea gives an EC of exactly zero while carrying a great deal of nitrogen, because an uncharged molecule
  carries no current. Asserted as a test, because it is the reason EC is a poor proxy for feed strength
  whenever urea is involved rather than an edge case to be smoothed over.

- **mM and meq/L, and the charge balance.** `ppm.AsMillimolar()` converts a profile to millimoles per
  litre; `ppm.IonBalance()` expresses it as charge in milliequivalents and reports how the two sides
  compare.

  Ppm is a mass unit and so flatters the light elements: 40 ppm of calcium and 40 ppm of magnesium are
  1.00 mM and 1.65 mM. Every published formulation — Steiner, Hoagland, the Dutch advisory tables — is
  stated in mM, so working from a paper recipe meant converting sixteen numbers by hand.

  The charge balance turned out to be more interesting than expected, and the first version of this entry
  described it wrongly as an error check. It is not: every salt is electrically neutral, so a recipe of
  nothing but salts balances exactly, and where it does not the gap is the acid or base the recipe itself
  contributes. `AcidEquivalents` reports that in meq/L of H⁺ — positive pulls pH down, negative pushes it
  up. Measured across the catalogue, fourteen of the seventeen macro salts come out at exactly zero;
  phosphoric acid at +1 proton per phosphorus, urea phosphate likewise, and dipotassium phosphate at −1,
  which are exactly the three salts with acid-base character. So the figure says whether a recipe needs
  more or less pH-down than the water alone would suggest.

  Micronutrients are excluded from the charge figures deliberately. Iron may be Fe²⁺ or Fe³⁺ and in
  chelated form the complex is an anion rather than a cation, so any charge for it is a guess, and at under
  5 ppm in total they would move the balance by less than 0.1 meq/L against a typical 25–30 — uncertainty
  added to a figure whose worth is that it is exact. Boron and silicon are excluded for a firmer reason: as
  boric and silicic acid they are undissociated at nutrient-solution pH. Urea contributes nitrogen in mM
  and nothing in meq, being a neutral molecule.

  Phosphorus is counted as H₂PO₄⁻ at one charge, the dominant species between pH 5.5 and 6.5. Above pH 7.2
  half of it is HPO₄²⁻; the library does not model pH, so the assumption is documented rather than
  computed. It is also what makes the acid-base figures come out in whole protons.

- **Bundles are generated from your own salts.** `NpkTools.CreateOptimizationService(shelf)` takes a list
  of salts and searches it the way the service searches the preset catalogue.

  This is the answer to "I want to use what I have". The catalogue offers eighteen macro bundles and so a
  dozen recipes to compare; a custom shelf used to be one bundle and therefore one recipe. Everything
  downstream is unchanged, because `CustomFertilizerBundleRepository` is an ordinary
  `IFertilizerBundleRepository` — the same solver, the same ppm calculator, the same concentrate split.

  The generation rule is hold-one-out: the first bundle holds every salt, and each of the others leaves
  out exactly one. It was chosen by measurement, not taste. Counting distinct recipes returned across
  three macro targets: one-source-per-element cross product scored 5, the hand-written catalogue 19,
  hold-one-out **21**, and holding out pairs and triples as well also 21. Depth beyond one buys nothing —
  a smaller subset either reproduces a recipe already found or solves nothing — so it is not implemented.

  The reason building bundles up scores so badly is worth recording: six simultaneous element targets need
  at least six salts to satisfy at non-negative weights, and a bundle assembled as one source per element
  rarely has six once overlapping salts collapse. The first version of this feature did exactly that and
  scored 5 against the catalogue's 19; it was replaced rather than tuned.

  `GeneratedBundles` reports what generation could not do: `UncoveredElements` names elements no supplied
  salt contains, and `CustomFertilizerBundleRepository.UnusableSalts` names salts carrying nothing any
  target can ask for. Without the first, a missing magnesium source appears as "no solutions" and sends
  someone hunting through their shelf for a mistake that is not there.

  Macro and micro split as the catalogue splits them — any micronutrient makes a salt a micro salt, so
  iron sulfate's incidental sulfur cannot be recruited to meet a sulfur target.

- **A/B concentrates.** `mix.AsConcentrate(concentrateLiters)` splits a working-strength recipe into two
  stock tanks and reports the dilution ratio and the dose per liter.

  This is what makes a calculated recipe usable more than once. Weighing six salts every watering is
  what stops people using one; mixing two tanks a month and dosing 10 ml of each is not. The whole
  recipe's salt goes into the smaller volume, so a 100-liter recipe in a 1-liter tank is 1:100 —
  concentrating changes how much water the salt goes into, never how much salt is needed, which is why
  the finished solution still lands on the same target the optimizer solved for.

  Two tanks rather than one for a chemical reason: calcium sulfate and the higher calcium phosphates are
  barely soluble, so what stays dissolved at working strength falls out of solution at 100×. Each salt's
  tank comes from its own `ConcentrateType`, which the preset catalogue already carries, so the split is
  data rather than re-derived chemistry. A custom salt has none unless its author sets one, so a tank is
  inferred from composition and the inference is reported — guessing silently is how someone's own
  sulfate ends up beside calcium.

  `HasPrecipitationRisk` flags calcium meeting sulfate or phosphate in one tank **from different salts**,
  and is documented as a rule of thumb rather than a solubility calculation. A single salt carrying both
  internally is deliberately not flagged: an audit of the catalogue found `Calcium Monobasic Phosphate`
  (Ca 15.9%, P 24.6% in one compound), which the naive rule would have false-positived. A check that
  fires on a legitimately soluble salt teaches users to ignore the check, so the guard is asserted in
  both directions — the false positive must not fire, and an internally-mixed salt must not suppress a
  genuine collision beside it.

- **Concentrates are checked against solubility.** `SolubilityTable` holds how much of each salt a litre of
  water takes at 20 °C, and `AsConcentrate` now reports whether the tanks can physically be mixed.

  Two checks, catching different mistakes. A single salt past its own limit is certain — arithmetic against
  a published figure — and monocalcium phosphate at 18 g/L is what binds first in practice, against
  potassium nitrate's 316 and calcium nitrate's 1290. The second is the tank as a whole:
  `ConcentrateTank.SaturationFraction` adds each salt's share of its own limit, and above 1 the tank cannot
  dissolve. That one was added after measurement, not by design: a 1:500 concentrate reaching 610 g/L in one
  tank passed the per-salt check with every salt comfortably inside its own limit, which is too permissive
  to be useful. Salts in a tank compete for the same water. The sum of fractions is the standard first-order
  screen — exact for a single salt, slightly optimistic for a mixture, since salts sharing an ion crowd each
  other out more than the sum suggests.

  `ConcentratePlan.MaxDilutionRatio` answers the question the warning raises: a 1:1000 concentrate that
  cannot dissolve may be fine at 1:600.

  **A salt with no published figure is reported rather than assumed safe.** The table covers 21 of the
  catalogue's 34 salts; the rest — calcium chloride hexahydrate, urea phosphate, the EDTA chelates, sodium
  silicate and selenate, the nitrate micro salts — carry no entry, because the figures in circulation for
  them disagree by more than the check would be worth. A chelate's solubility depends on the formulation, a
  deliquescent hydrate's on which hydrate it is. Guessing would be worse than declining: a wrong limit
  either blocks a tank that would have mixed or passes one that will not. Those salts come back in
  `ConcentratePlan.UnknownSolubility`, `SaturationFraction` is null rather than a partial sum, and no
  ceiling is computed — the missing salt could be the one that binds. `SolubilityTable.With` takes a figure
  off a bag label for a salt of your own.

  A test asserts that every name in the table resolves to a real catalogue salt. It exists because the
  first version of the table misspelled five micro-salt names, and a name that matches nothing fails
  silently: the salt reports as unchecked and the check appears to work.

  **The figures were then reviewed against published values, and three were wrong.** The other eighteen
  were confirmed, several to the digit — magnesium sulfate heptahydrate 710, MKP 226, dipotassium phosphate
  1490, potassium sulfate 111, boric acid 49, iron(II) sulfate heptahydrate 256, copper sulfate
  pentahydrate 320, sodium molybdate dihydrate 840, calcium nitrate tetrahydrate 1290.

  | salt | was | now | why it was wrong |
  | --- | --- | --- | --- |
  | Ammonium nitrate | 1500 | **1920** | the 10 °C figure had been used instead of the 20 °C one |
  | Magnesium nitrate hexahydrate | 1250 | **420** | the anhydrous salt's figure under the hydrate's name |
  | Zinc sulfate monohydrate | 600 | **350** | same, and the heptahydrate's 965 was in circulation too |

  The last two overstated the limit, which is the direction that matters: the check passed tanks that cannot
  dissolve. A magnesium-nitrate-fed recipe at 1:100 needs 528 g/L where 420 is the limit, and the old figure
  waved it through; the computed ceiling for that mix moves from 1:237 to 1:80.

  The cause in both cases was the basis, not the arithmetic. Handbooks report a hydrate's solubility two
  ways — as the hydrate, or as the anhydrous salt it contains — and the two differ by a factor of two for
  magnesium sulfate. The table now documents its basis explicitly (grams of the salt *as the catalogue names
  it*, water of crystallisation included, per litre of water at 20 °C) and carries each published
  "g per 100 mL" entry as a trailing comment, so any value can be re-checked without unit arithmetic.

  A test now pins **all** 21 figures rather than the five lowest. The earlier test pinned only the low ones,
  reasoning that those bind first — and none of the three wrong values was among them, so the suite passed
  while the table was wrong. The table's size is pinned too, so a new entry cannot be added unasserted.

- **The physical constants are pinned against published values.** The atomic weights, ionic charges and molar
  conductivities were checked and are now asserted through the conversions that use them, since they are
  internal.

  Nothing else in the suite would notice these being wrong: a mistaken atomic weight shifts every mM and meq
  figure by a few percent and no test fails, and a mistaken molar conductivity moves EC in a way that reads
  as ordinary model error. All sixteen atomic weights match the IUPAC standard values, and the ten
  conductivities match the CRC infinite-dilution table cross-checked against a second compilation. H₂PO₄⁻ is
  the one with real spread in the literature — 31.8 to 36 depending on source — which moves total EC by under
  half a percent, since phosphate is about 2% of a feed's conductivity. A test also asserts the divalent
  values are per mole of ion rather than per equivalent, the distinction that would otherwise halve them.

### Found by pre-release review

An adversarial review of this release, run before publishing, turned up three defects in the new code. All
three were reproduced, fixed and pinned by regression test. The existing suite had passed over all of them.

- **`MaxDilutionRatio` discarded the limits it knew when a tank held one salt it did not.** A tank with a
  custom salt beside an over-limit MKP reported no constraint of its own, so the ceiling came from the other
  tank entirely: 1:1290 for a tank whose MKP stops dissolving near 1:45, a factor of 28 in the direction that
  ruins a batch. The ceiling is now computed from the salts with known limits and ignores the rest, which
  loosens the bound but never discards a constraint. Salts left out of it are named in `UnknownSolubility`, so
  a non-empty list means the ceiling is optimistic. This is the one place the reasoning differs from
  `SaturationFraction`, which stays null on an unknown because a partial sum there would read as a verdict on
  the tank.

- **The conductivity estimate went non-monotonic and reached zero.** The Kohlrausch correction was applied
  unbounded, so it turned the estimate downwards past an ionic strength of about 1.1 and hit exactly zero
  near 3.3 — a saturated solution reported no conductivity at all, silently, with no NaN or exception. That
  range is reachable through the library's own flagship path: a working feed in a 1:100 concentrate tank sits
  near 2.5. The correction is now frozen at the top of the range it was anchored on, which keeps the figure
  monotonic and non-zero, and the new `IsWithinValidatedRange` says when it should be read as an ordering
  rather than a measurement. Nothing inside the anchored range moved — the KCl standards still come out at
  +0.1%, +0.3% and −3.9%.

- **A stale figure in the shipped XML documentation.** The remark on `WaterProfile.EstimateConductivity`
  quoted 456 µS/cm where the code, the README and the tests all say 454, left over from an earlier
  coefficient. It would have reached users through IntelliSense.

### The calculator app

Not a package, and not part of the published API — `web/SYT.NPKTools.Calculator` is a Blazor WebAssembly
app in the repository that runs the whole chain in one page. It exists because "runs in the browser" was a
README claim, and an app that does it is the proof. There is no server, no backend and no `HttpClient`;
the simplex runs client-side. `IsPackable=false` keeps it out of `dotnet pack`.

- **A setup persists three ways, and they are not alternatives.** Local storage answers "don't lose my
  work when I close the tab" and cannot cross browsers. The link answers "carry this elsewhere, or send it
  to someone". The file answers "keep several of these, and edit them". Any two of the three leave a real
  question unanswered, which is why all three are there.

  The link and the file encode the same state differently on purpose. A link has to paste into a chat
  window, so it stores salts as catalogue positions, records only the ones you unticked, and drops water
  elements left at zero — a target, a water analysis, a concentrate volume and one excluded salt come to
  about 140 characters. A file is an archive someone may open years later, so it is indented JSON spelling
  out salt names.

  The catalogue size travels with the positions. A link written against a different version of the library
  would otherwise select the wrong salts silently; instead its salt selection is dropped and reported, and
  the rest of the link still applies.

- **The app deploys itself to GitHub Pages**, which is the only way "runs in the browser" becomes
  something a grower can check rather than a developer's claim. A static host needs three things a Blazor
  app does not get for free, and each is a blank page if missed: the `<base href>` has to name the project
  subpath, `.nojekyll` has to exist or Jekyll drops `_framework` for starting with an underscore, and
  `index.html` has to be served as `404.html` or a refreshed deep link dies. The base href is rewritten in
  the workflow rather than committed, so `dotnet run` locally still serves from the root.

- **Globalization data is left out of the app.** The three ICU files were 2.5 MB on disk and 1.1 MB of
  first load, and this app has no use for them: the interface is English and every number is parsed and
  formatted through the invariant culture deliberately. The published site is now 5.2 MB of files and
  1.7 MB in brotli. Verified to have moved no figure — the documented tap-water anchor still reads exactly
  454 µS/cm, 2.27 meq/L and 139 ppm HCO₃⁻ in the published build served from a project subpath. It also
  makes a comma decimal separator impossible to misread as one, which is the safer failure: 1,5 grams
  taken as 15 would be a tenfold weighing error.

- **Pasting a link into an already-open tab now applies it**, which is how a shared link actually gets
  used. A fragment-only change does not reload the page, so reading the address once at startup ignored
  exactly that case — the app was correct when the link opened a new tab and silently did nothing when it
  did not. It now follows `LocationChanged`, guarded so that rewriting the address on every keystroke does
  not re-apply and re-render its own output. Verified against a stamped live document: no reload occurs,
  the setup transfers, the Back button works, and editing afterwards still updates the link.

## [1.0.0-preview.2] - 2026-08-01

**A new package line.** `SYT.NPKTools` replaces the six `NPKTools.*` packages, which receive no
further updates. The version resets to 1.0.0 because the package identity is new; in terms of code
this is a direct continuation, carrying every fix listed under *Inherited from the NPKTools line*
below.

The find-and-replace table for moving off the old packages is in
[README.md](README.md#migrating-from-npktools-1x).

### One package instead of six

`NPKTools.Core`, `NPKTools.Optimizer`, `NPKTools.Optimizer.Preset`, `NPKTools.Optimizer.PPMCalc` and
`NPKTools.Optimizer.PpmTargetParser` are now a single `SYT.NPKTools`, plus one optional add-on for the
DI one-liner (see below).

The split cost consumers something and bought them nothing. Five of the six projects had the same
single external dependency and came to 161 KB of IL together, so nobody was avoiding a meaningful
download by taking a subset. Meanwhile a first-time user had to know which three of six packages made
a working setup, and every release multiplied version-matrix combinations that were never tested
apart.

- **Namespaces are flattened** from 24 to 4: `SYT.NPKTools`, `.Fertilizers`, `.Nutrients`,
  `.Optimization`. The old tree had namespaces named after the type inside them
  (`NPKTools.Core.Domain.PpmTarget` containing `PpmTarget`), which forced awkward qualification.
- **`ThrowIf`, `ReportFormatter`, `Labels`, `Names` and `OptimizationSettings` are `internal`.** They
  were public only because they had to cross package boundaries. `ElementFieldBase` and the
  `*BuilderBase<T>` types stay public — the public value objects and builders derive from them.
- **`FindSolutions` returns `FertilizerSolutions`** instead of a
  `(Solutions Macro, Solutions Micro)` tuple, so the shape is named, documented and extensible.
  It carries `Empty` and `IsEmpty`.

### `SYT.NPKTools` has no dependencies

The four `AddNpkTools*()` extension methods are replaced by a `NpkTools` factory —
`CreateOptimizationService()`, `CreateOptimizer()`, `CreatePpmCalculator()`, `CreateTargetParser()`,
`CreateBundleRepository()` — and `Microsoft.Extensions.DependencyInjection.Abstractions` is no longer
a dependency of the library. It depends on nothing at all.

An `IServiceCollection` extension method requires that package, and it was the only thing in the
library that did. It was never necessary for the library to carry it: `IServiceCollection` belongs to
the consuming application, which already has it, so registration is one line per service against the
factory.

Two things improve as a side effect:

- **Substituting a solver is an explicit argument**, `CreateOptimizationService(mySolver)`, rather than
  "register yours before `AddNpkTools()` or `TryAdd` silently keeps the default". That ordering rule
  needed two tests to pin down and could fail quietly; an argument cannot.
- **Nothing in the package can conflict with a consumer's version graph**, because there is nothing in
  it to conflict.

For the record the removed dependency was cheap — 66 KB, no transitive dependencies of its own under
`net10.0`, and already present in the `Microsoft.AspNetCore.App` shared framework and in any Blazor
application. This change is about the library not imposing a hosting concern on callers who did not ask
for one, not about download size.

### A second, optional package for the one-liner

**New: `SYT.NPKTools.DependencyInjection`.** It contains one extension method:

```csharp
services.AddNpkTools();          // or AddNpkTools(mySolver)
```

This is the only legitimate reason to split a package — isolating a dependency — and it is why the
main package can be dependency-free while a one-line registration still exists. Take it if you want
the extension method; skip it and register the factory results yourself, losing nothing.

Notes on its design:

- It lives in the `Microsoft.Extensions.DependencyInjection` namespace, the convention for
  `IServiceCollection` extensions, so a typical `Program.cs` needs no extra `using`.
- The solver is a parameter, not a registration-order rule, so the footgun the old
  `AddNpkToolsOrToolsSolver()` mechanism had does not come back. `TryAdd` is used only to make calling
  the method twice idempotent.
- Registrations are factory delegates, so nothing is constructed for a service the application never
  resolves.

### Google OR-Tools is no longer shipped

`NPKTools.Optimizer.OrTools` is gone, and with it `AddNpkToolsOrToolsSolver()`. The GLOP solver now
lives at `tests/SYT.NPKTools.OrToolsOracle`, which is not published.

This is what makes the browser story real rather than conditional. OR-Tools distributes native
binaries only for linux-x64/arm64, osx-x64/arm64 and win-x64 — there is no `browser-wasm` build — so
while a shipped OR-Tools package existed, "runs in the browser" depended on which package you
installed. Now every published byte is managed code.

Nothing is lost in validation terms: the oracle is exactly how the managed solver's correctness is
established, and it is also the benchmark baseline, which is why it is its own project rather than a
file inside a test assembly. `IOptimizationProblemSolver` remains public, so a consumer who wants GLOP
at runtime passes their own implementation to `NpkTools.CreateOptimizationService(...)` — the oracle is
a complete worked example of doing that.

### Packaging

- Package ids `SYT.NPKTools` and `SYT.NPKTools.DependencyInjection`, titled `SYT NPKTools` and
  `SYT NPKTools Dependency Injection`, matching the other `SYT.*` packages.
- The licence ships as a file inside the package rather than as an SPDX expression, so the exact text
  is in what consumers downloaded.
- One README, packed from the repository root, so the NuGet page and the GitHub landing page cannot
  drift apart. Its images use absolute URLs because NuGet does not resolve relative paths.
- Test projects consolidated from six to three — `SYT.NPKTools.Tests`,
  `SYT.NPKTools.IntegrationTests`, `SYT.NPKTools.OrTools.Tests` — because the old split mirrored
  package boundaries that no longer exist. **418 tests**, unchanged in coverage.

---

## Inherited from the NPKTools line

Everything below shipped in the `NPKTools.*` packages and is present in `SYT.NPKTools 1.0.0-preview.2`.
It is kept here because it is the actual history of this code, not of a package id.

### Fixed

- **Reports were locale-dependent.** `ReportFormatter.AppendLineIfNonZero` formatted its decimal
  branch with the ambient culture while the integer branch used the invariant culture, so the same
  fertilizer rendered as `Weight: 100,000` on one machine and `Weight: 100.000` on another. All
  report output — `Fertilizer.Report()`, `Ppm.Report()` and `Fertilizer.GetNutrientSummary()` — is
  now invariant. `GetNutrientSummary` was affected separately through its `:N2` format specifier.
- **Sodium could not be parsed.** The target parser omitted `Na` from its set of accepted elements
  even though it read a sodium target back out, so `"Na=5"` threw `FormatException` and the sodium
  target was always zero.
- **`FertilizerPrice.Value` and `RangeFactorSettings.Value` were public mutable fields**, letting
  callers overwrite a validated value and bypass the positive/range checks. Both are now get-only
  properties, matching every other value object.
- **`ArgumentNullException.ThrowIfNull` was called on `ConcentrateType`**, an enum, where it is a
  no-op.
- **The mapper threw a bare `ArgumentOutOfRangeException`** with no parameter name or message from
  its unreachable default branch.
- **One-sided constraints always came back infeasible from the managed solver.** A non-finite bound
  is the only way `OptimizationConstraint` expresses "≥ only" or "≤ only", and it went straight into
  the right-hand side, leaving an artificial variable basic at infinity. `2 ≤ x + y ≤ +∞` returned
  null while OR-Tools solved it. A non-finite bound now contributes no row on that side.
- **The managed solver could report a wrong answer as a success.** On badly scaled problems it
  returned points violating `x ≥ 0` by as much as 0.88. Every result is now verified against the
  original constraints in one O(mn) pass and downgraded to null if it does not hold. Found by
  differential testing against GLOP over ~16,200 adversarial random LPs.
- **A `NaN` bound produced a `NaN` "solution" reported as success.** NaN bounds and coefficients are
  now rejected with `ArgumentException`.
- **The managed solver silently ignored coefficients naming an undeclared variable**, so a typo
  became a zero. It now throws `KeyNotFoundException`, as the OR-Tools backend already did.
- **An infinite coefficient produced a wrong answer reported as success.** `1 ≤ ∞·x ≤ 2` returned
  `{x = 0}` while GLOP correctly reported infeasible: the guard checked only for NaN, and verification
  could not catch the result either, because `∞ × 0` is NaN and every comparison against NaN is false,
  so the row looked satisfied. Non-finite coefficients — in constraints and in the objective — are now
  rejected with `ArgumentException`.
- **A contradictory infinite bound was accepted as feasible.** A *lower* bound of `+Infinity` means
  `Ax ≥ +Infinity`, which nothing satisfies, but it was treated as "unbounded on this side" and the row
  was silently dropped; the same for an upper bound of `-Infinity`. Both now throw. Only the
  outward-facing directions express a one-sided constraint.
- **Verification was vacuous for very small rows.** The allowance was
  `1e-6 × max(1, term magnitude)`, so a row bounded near `1e-7` was permitted a deviation larger than
  the entire constraint. It is now purely relative to each row's own scale, taken as the larger of the
  term magnitudes and the finite bounds. Re-checked for false negatives afterwards over 7,200
  differential problems spanning `1e-5` to `1e5`: none, and the one apparent disagreement turned out to
  be GLOP returning a point that violated a constraint by 6% relative.

### Added

- **A fully managed solver.** `SimplexOptimizationSolver` is a two-phase primal simplex using Bland's
  rule, with no native dependencies, and it is the default behind `IOptimizationProblemSolver`.

  The problem size justifies a dense tableau: a macronutrient bundle is at most 16 variables and 7
  range constraints, and a full preset search is 40 such problems. Equivalence with GLOP is asserted
  by 60 tests — 20 over the curated preset bundles across 11 target profiles, and 40 randomized
  synthetic catalogues (11 feasible, 29 infeasible). Differential testing over 17,760
  mapper-generated problems found no disagreement: worst constraint violation 1.4e-14, worst relative
  cost gap 5.8e-16.

  It is not a general-purpose LP solver, and the class documentation says so. Differential testing puts
  the safe band at roughly 1e-6 to 1e5 in coefficient magnitude. Outside it the solver can stop at a
  suboptimal vertex or report no solution where one exists — and note this does not require an
  ill-conditioned problem, because the pivoting tolerance is absolute, so a uniformly large but
  perfectly conditioned problem fails too. Every answer is verified against the original constraints to
  a relative 1e-6 before being returned.

  Verified in the browser: the full pipeline was published to `browser-wasm` and executed, producing
  11 macro solutions landing exactly on an `N=150 P=50 K=200 Ca=100 Mg=50 S=60` target. (Plain
  150/50/200 N/P/K yields 4, in both backends.)
- **The test suite actually runs.** No test project referenced `xunit.runner.visualstudio`, so
  `dotnet test` reported "No test is available" for all six assemblies and 283 tests never executed —
  in CI or locally. That is why two culture-dependent failures sat unnoticed in the repository.
- **Direct unit tests for the default solver.** Its coverage had been entirely differential against
  OR-Tools, which only runs where the OR-Tools native binaries exist, so on an unsupported RID the
  shipped solver had no coverage at all. There are now 22 tests with hand-computed optima, including
  the maximization path — previously exercised by zero tests in the suite, so a sign error would have
  shipped green — the unbounded and infeasible paths, and every documented guard clause.
- **Regression tests for both culture and sodium bugs**, verified to fail when the fix is reverted.
  Report output is asserted identical across de-DE, ru-RU, fr-FR and en-US.
- **`CancellationToken` support** on `IFertilizerOptimizationService`. A macro search solves 36 linear
  programs in sequence — the 18 bundles once with the sulfur target and once without — and previously
  could not be interrupted.
- XML documentation shipped in the package, plus SourceLink, deterministic builds and `.snupkg`
  symbol packages.
- A `CHANGELOG.md`, `SECURITY.md`, `.editorconfig`, `global.json`, Dependabot configuration,
  issue/PR templates, and a BenchmarkDotNet project.

### Changed

- **Target framework `net10.0`** (was `net8.0`).
- **Test dependencies:** xunit 2.7.1 → 2.9.3, NSubstitute 5.1.0 → 6.0.0,
  Microsoft.NET.Test.Sdk 17.9.0 → 18.8.1, Google.OrTools 9.9.3963 → 9.15.6755.
  `FluentAssertions` 6.12.0 is replaced by **AwesomeAssertions 9.4.0**, the Apache-2.0 community fork
  of FluentAssertions 7, because FluentAssertions 8+ requires a paid commercial licence.
- **Removed** the dead `Microsoft.AspNetCore.Mvc.Testing` reference from every test project (the
  repository contains no ASP.NET code), the redundant `xunit.assert` reference, and duplicate
  `ProjectReference` entries.
- NuGet versions moved into `Directory.Packages.props` (Central Package Management) and shared package
  metadata into `src/Directory.Build.props`.
- The build treats warnings as errors with `AnalysisLevel: latest-recommended`. All 105 pre-existing
  warnings were resolved rather than suppressed, apart from documented, narrowly scoped exceptions.
- **API cleanup.** The parameterless constructors and property setters on `Fertilizer`,
  `FertilizerAttributes`, `Ppm`, `PpmTarget` and `SolutionFinderSettings` are gone — they left
  non-nullable properties null and produced 144 `CS8618` warnings, and nothing used them. `Solution`
  and `Solutions` are `IReadOnlyList<T>` rather than deriving from `List<T>`, so a result cannot be
  mutated after the optimizer produced it. Search methods return `Solutions.Empty` instead of `null`.
  `IFertilizerBundleRepository.Marco()` → `Macro()` and `PpmTargetBuilder.AddLitters` → `AddLiters`
  fix misspellings in the public API. 13 leaf types were sealed.
- `ThrowIf.NullOrEmpty` no longer enumerates to decide emptiness. It read the count via `Any()`, which
  starts enumerating; it now reads `Count` from `IReadOnlyCollection<T>` or `ICollection<T>`.
  `Enumerable.TryGetNonEnumeratedCount` alone was not sufficient — it does not recognise
  `IReadOnlyCollection<T>`, which is what `Solution` and `Solutions` are.
- **Documentation that was wrong rather than merely thin was corrected.** The tolerance rule was
  inverted: the allowed deviation is `target × (1 − min(rangeFactor, elementPrecision))`, so the looser
  of the two precisions decides and raising the range factor *tightens* the search. `FertilizerWeight`
  was documented as "kilograms or pounds" when the ppm arithmetic requires grams. The OR-Tools solver
  declared an `InvalidOperationException` it never throws. Only iron tracks four chelate forms, not
  every chelatable element. Quick-start snippets were missing usings and never mentioned that
  `ServiceCollection` needs `Microsoft.Extensions.DependencyInjection` rather than the abstractions
  package the library references — so the examples on the package pages did not compile as shown. Every
  snippet is now compiled and run as part of preparing a release.
- CI runs build, test and pack on Linux, Windows and macOS for every push and pull request. Publishing
  is triggered by a version tag, which is checked for valid SemVer and against the committed
  `<Version>` before anything is built — a version pushed to NuGet.org can be unlisted but never
  replaced. CodeQL scanning runs through the repository's GitHub default setup.

## NPKTools 1.1.6 and earlier

See the [commit history](https://github.com/i7aket/NPKTools/commits/main) for releases before this
changelog was introduced.
