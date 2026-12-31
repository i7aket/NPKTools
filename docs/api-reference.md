# API reference

**The XML documentation is the authority**, and it ships inside the package, so your IDE already knows more
about a signature than this page can. CS1591 is enforced in `src/`, which means a new public member without
a `<summary>` breaks the build — with carve-outs worth knowing about, because they are exactly the members
you will look up and not find. `.editorconfig` switches it off for `ValueObjects/`, `Builders/` and
`Internal/`, so every `FertilizerBuilder.Add…` method and every value object's `.Value` is undocumented by
design.

What this page gives you is the shape: which of the public types you actually touch, in what order, and
which of them you can substitute.

For working code see [examples](examples.md); every snippet there is a test. For why it is arranged this
way, [architecture](architecture.md).

## The entry point

`NpkTools` is a static factory in namespace `SYT.NPKTools`. Nothing it returns needs constructing by hand.

| Method | Returns | Use it when |
|---|---|---|
| `CreateTargetParser()` | `IPpmTargetParser` | you have a target as a string |
| `CreateOptimizationService(IOptimizationProblemSolver? solver = null)` | `IFertilizerOptimizationService` | you want recipes from the curated catalogue |
| `CreateOptimizationService(IEnumerable<Fertilizer> salts, BundleGenerationSettings? settings = null, IOptimizationProblemSolver? solver = null)` | `IFertilizerOptimizationService` | you want recipes from your own shelf |
| `CreateOptimizer(IOptimizationProblemSolver? solver = null)` | `IFertilizerOptimizer` | you want one linear program over one list of salts, not a search |
| `CreatePpmCalculator()` | `IPpmCalculationService` | you have weights and want to know what is in the tank |
| `CreateBundleRepository()` | `IFertilizerBundleRepository` | you want the catalogue's own bundles |
| `CreateBundleRepository(IEnumerable<Fertilizer> salts, BundleGenerationSettings? settings = null)` | `CustomFertilizerBundleRepository` | you want bundles from your own shelf |

The other door is **`RecipeFinder.Find(request)`** in `SYT.NPKTools.Recipes`: one recipe for macro and micro
together, and the closest one when the target is out of reach. See [below](#the-closest-recipe).

The `solver` parameter defaults to `SimplexOptimizationSolver`, which is fully managed and therefore works
everywhere .NET runs, WebAssembly included. That default is why the calculator is a static site.

## The interfaces

Six, spread over three namespaces — `SYT.NPKTools.Nutrients`, `SYT.NPKTools` and
`SYT.NPKTools.Optimization`.

```csharp
// SYT.NPKTools.Nutrients
PpmTarget Parse(string input);                                                    // IPpmTargetParser
Ppm CalculatePpm(IReadOnlyList<Fertilizer> collection, double waterLiters = 1);   // IPpmCalculationService

// SYT.NPKTools — the search
Solutions FindMacroSolutions(PpmTarget target, CancellationToken cancellationToken = default);   // IFertilizerOptimizationService
Solutions FindMicroSolutions(PpmTarget target, CancellationToken cancellationToken = default);
FertilizerSolutions FindSolutions(PpmTarget target, CancellationToken cancellationToken = default);
IReadOnlyList<IReadOnlyList<Fertilizer>> Macro();                                        // IFertilizerBundleRepository
IReadOnlyList<IReadOnlyList<Fertilizer>> Micro();

// SYT.NPKTools.Optimization — the seams
Solution? Optimize(PpmTarget target, IReadOnlyList<Fertilizer> sourceCollection, SolutionFinderSettings settings);   // IFertilizerOptimizer
Dictionary<string, double>? Solve(OptimizationProblem problem);                                            // IOptimizationProblemSolver
```

**Every `Find…` takes a `CancellationToken`, and you should pass one.** Each call runs a linear program per
bundle, so a large shelf takes a noticeable amount of time.

**Only one of the six is substitutable through `NpkTools`:** `IOptimizationProblemSolver`, an optional parameter of
everything that optimizes. For an optimizer or a bundle repository of your own, pass both to
`new FertilizerOptimizationService(optimizer, bundles)`. The classes behind the other interfaces are not public.

`IOptimizationProblemSolver` is the seam that matters. The managed simplex is the default; the repository's
differential tests substitute OR-Tools and check that the two agree, which is how the managed one earns
being trusted.

## What you get back

**`Solutions`** is `IReadOnlyList<Solution>` with a `Solutions.Empty`. Several recipes are returned because
several reach the target; they differ in which salts they use. Nothing is "best" — that depends on what is
on your shelf and what you would rather spend. An empty set with **`NothingToAdd`** means the target needs no
salts, usually because the water already covers it; an empty set without it means no mix reaches the target.
It speaks only for the elements that search covers: from a macro search it says nothing about the micronutrients.

**`Solution`** is `IReadOnlyList<Fertilizer>` plus `WaterLiters`. Each `Fertilizer` in it carries the
`Weight` to measure out. **`Substitutes`** lists the salts left out because one in the recipe has exactly the
same composition and price — a second bag under another name — each with the weight that would replace it.
From `IFertilizerOptimizer.Optimize` an empty `Solution` means nothing needs adding, and null that no mix
reaches the target.

**`FertilizerSolutions(Solutions Macro, Solutions Micro)`** — what `FindSolutions` returns, with
`IsEmpty` and `FertilizerSolutions.Empty`.

**`Ppm`** — what is actually in the tank, one property per element (`Nitrogen`, `Phosphorus`, … `Sodium`),
each a value object with a `.Value`, plus `Liters` and `Report()`. Six extension methods turn it into the
other things a grower reads:

```csharp
// PpmExtensions
ConductivityEstimate EstimateConductivity(this Ppm ppm, double bicarbonateMeqPerLiter = 0);
MolarProfile AsMillimolar(this Ppm ppm);        // mM, how a feed chart is written
NutrientRatios Ratios(this Ppm ppm);           // NO₃:NH₄, K:Ca, Ca:Mg …
IonBalance IonBalance(this Ppm ppm);           // the same solution as charges, in meq/L
Ppm Plus(this Ppm solution, WaterProfile water);   // what the water and the salts come to together
IReadOnlyList<FertilizerContribution> Breakdown(this Solution solution, IPpmCalculationService calculator);   // which salt brings what
```

The bicarbonate parameter on the first is not decoration: a water's bicarbonate conducts, so leaving it at
zero understates the EC of anything mixed into real water. Pass `water.EstimatedAlkalinity()`, or
`AcidPlan.RemainingBicarbonate` when the water is acidified. This overload is for a finished feed; for the water
itself call `water.EstimateConductivity()`.

**`ConductivityEstimate`** — `MilliSiemensPerCm`, `MicroSiemensPerCm`, `IdealMicroSiemensPerCm`,
`AsTdsPpm(double scale = 500)`, a property per ion's contribution, `IonicStrength`, `Correction`,
`FinishedSolutionFactor`, `ValidatedIonicStrength` and **`IsWithinValidatedRange`**. `MicroSiemensPerCm` is the
ideal sum times `Correction`; for a feed `Correction` includes `FinishedSolutionFactor`, 0.89, for water it does not.
Take a feed's figure as give or take 10%: [the guide](guide.md#predict-what-the-ec-meter-will-say) has the
published solutions behind that and what they do not prove. `IsWithinValidatedRange` is false above an ionic strength
of 0.06 mol/L, about 4 mS/cm; a concentrate is far past it.

**`NutrientRatios`** — `NitrateToAmmonium`, `NitrogenToPotassium`, `PotassiumToCalcium`,
`CalciumToMagnesium`, `PotassiumToMagnesium`, `NitrogenToSulfur`, `NitrogenToPhosphorus`, `TotalPpm`. Each
ratio is `double?`, null when the denominator is zero — a null is not a zero, and displaying it as one
would be a lie about the mix.

**`IonBalance`** — the same solution as charges in meq/L per ion, plus `Total`, `AcidEquivalents`,
`RelativeDifference` and `IsChargeNeutral`. This is what makes a charge imbalance visible, and
`AcidEquivalents` is how the app reports what the acid contributed.

## The closest recipe

```csharp
static RecipeResult Find(RecipeRequest request, IOptimizationProblemSolver? solver = null, CancellationToken cancellationToken = default);   // RecipeFinder
```

**`RecipeRequest`** — `Target` (the whole target, *not* one already passed through `AdjustFor`: the finder
deducts the water itself), `Fertilizers` (macro and micro together), `Water` and `Acid`, both optional, and
`Limits`, which are [`RecipeLimits.Default`](#safety-limits) unless you set them.

**`RecipeResult`** — `Outcome` is `Found`, `NothingToAdd` (the water covers it) or `Impossible` (nothing on the
shelf brings it closer). In `Recipes` the recipe comes first. When it is exact, the other exact recipes that do
without one of its salts follow, lightest first. Three lists say what the shelf and the water have to do with it:

- **`Unsupplied`** — elements that are short and that no usable salt carries. There can be a recipe all the same.
- **`OutOfReach`** — those of N, P, K, Ca and Mg that a salt does carry, but too little of: not even half of what is
  short can be made up without taking another of the five as far over. With 4-18-38 (0.3 % Mg) and no magnesium
  sulfate that is magnesium. The half is a guideline. An element a safety limit holds back that far is here too.
- **`InWater`** — what the water and the acid hold against the target before any salt goes in. `NothingToAdd` can
  also mean far too much: read the deviations here. **`WaterWarnings`** says which safety limits that alone is over.

**`Recipe(Solution Mix, Ppm InTank, IReadOnlyList<RecipeElement> Elements, IReadOnlyList<LimitWarning> Warnings)`** — `Mix` is what to weigh out,
`InTank` what the salts, the water and the acid come to together. **`Status`** is `Exact` or `Approximate` and
**`WorstDeviation`** the largest miss, as a fraction, among every element with a target, sulfur and
micronutrients included. Each `RecipeElement(string Element, double? Target, double Actual)` has a `Deviation`;
an element that came uninvited is listed with a null target.

Four linear programs in a row decide it: the largest miss among N, P, K, Ca and Mg, then the sum of all misses
but sulfur's, then sulfur, then the weight. Each keeps what the ones before it achieved. The first leaves out a
shortage that is `Unsupplied` or `OutOfReach`, and whatever the water is already over by: the others would be free
to miss by as much. A source just rich enough to count can still take another element up to half over, and several
such sources together somewhat more, so read `WorstDeviation`.

### Safety limits

A closer recipe is not worth a poisoned crop, so these come before the four steps. They are for the finished
solution: salts, water and acid together.

| `RecipeLimits` | Default | What happens | Where the figure is from |
|---|---|---|---|
| `AmmoniumShare` | 0.10 of all nitrogen, ammonium and urea together | never exceeded by the salts | the middle of the 5–15 % in [Eurofins, *Manual Nutrient Solutions*][eurofins]; counting urea in is our guideline |
| `Chloride` | 35 ppm | never exceeded by the salts; a `Cl` target replaces it | 1 mmol/L, the most the same manual puts in a feed on substrate (tomato, gerbera) |
| `Iron` | 5 ppm | warning | [FAO 29, tables 21 and 24][fao] |
| `Manganese` | 2 ppm | warning | guideline: the top of the range of most solutions, [Jones 2005 in Oklahoma State HLA-6442][osu] |
| `Zinc` | 2 ppm | warning | FAO 29, table 21, for irrigation water |
| `Copper` | 0.2 ppm | warning | FAO 29, table 21: toxic to a number of plants at 0.1–1.0 mg/L in nutrient solutions |
| `Boron` | 1 ppm | warning | [FAO 29, section 4.1.3][fao5]: 1 to 2 mg/L may be toxic; lettuce and tomato take more, strawberry less |
| `Molybdenum` | 0.15 ppm | warning | guideline, no toxic level found: the most Eurofins accepts around the roots is 0.144 |

[eurofins]: https://cdnmedia.eurofins.com/european-west/media/953249/160825_manual_nutrient_solutions_digital_en.pdf
[fao]: https://www.fao.org/3/T0234E/T0234E06.htm
[fao5]: https://www.fao.org/3/T0234E/T0234E05.htm
[osu]: https://extension.okstate.edu/fact-sheets/hydroponics.html

**`Recipe.Warnings`** has a `LimitWarning(string Element, double Actual, double Limit)` for everything the tank is over
on, asked for or not. For `N` the figures are of the ammonium and amide nitrogen. Show them even for an `Exact`
recipe: ask for 5 ppm of boron and that is what you get, exactly. `RecipeLimits.Check(ppm)` does the same for any
`Ppm`. There is no line for 1 ppm of ammonium and amide nitrogen or less: a tenth of next to nothing is no measure (a
guideline as well). Water that is over by itself cannot be mended: the salts then add no chloride, and keep their own nitrogen to the
share.

**A micronutrient's own salt is dosed for that micronutrient only.** Iron sulfate stays out unless iron is in the target,
even if it is the only sulfur on the shelf; sulfur is then `Unsupplied`. With `Mn=0.5`, manganese nitrate gives 0.5 ppm of
manganese and not a source of nitrogen. A salt counts as such when it holds more than one part of the micronutrient to ten
of N, P, K, Ca, Mg and other micronutrients together. That is a guideline: the metal salts and chelates in the catalogue
hold more than ten, 4-18-38 and calcium nitrate with 0.3 % of boron about a tenth of one. It goes for silicon and selenium too, so potassium
silicate needs a silicon target.

**A mix of trace elements is dosed for those elements, not for the calcium, potassium or magnesium in it**, but it cannot
meet each of them. The finder takes the dose with the smallest sum of relative misses, so there can be more of one and
less of another than the target asks. With 3.84 % Fe, 2.57 % Mn, 0.53 % Zn, 0.53 % Cu, 0.52 % B and 0.13 % Mo for
`Fe=2 Mn=0.5 Zn=0.3 B=0.3 Cu=0.05 Mo=0.05`, manganese is met, copper comes to 0.10 ppm and iron to 0.75. Salts of single
elements next to it make up what is short. Read `Elements`: `Warnings` speaks only of the limits.

**A bag with micronutrients in it takes part whole**, whatever it brings: 4-18-38 at the rate a tomato target needs holds
1.3 ppm of boron and 0.33 of copper, and both are in `Warnings`. If another mix comes equally close to N, P, K, Ca
and Mg and stays under the limits, that one is taken.

**What there is no limit for:** sodium, silicon and selenium, and N, P, K, Ca, Mg and S beyond their targets. Crops
differ too: none of the figures is a promise for yours. No recipe has been checked against a grown crop.

## The target and the water

**`PpmTarget`** — one property per element named by symbol (`N`, `P`, `K`, `Ca`, `Mg`, `S`, `Fe`, `Cu`,
`Mn`, `Zn`, `B`, `Mo`, `Cl`, `Si`, `Se`, `Na`) plus `Liters`. `IPpmTargetParser.Parse` reads
`"N=150 P=50 K=210 L=100"`; `L` is the reservoir volume. **`Unset`** lists the elements the string or the builder
did not mention. Their value reads as 0, but `RecipeFinder` leaves them free, where `S=0` means no sulfur at all.
`FindMacroSolutions` does so for sulfur only.

**`TargetPreset`** — four ready-made targets (`Starter`, `Hoagland`, `Steiner`, `Tomato`, and `All`), each with `Id`,
`Label`, `Elements` (a string for the parser, without the volume) and `Source`, the address of the publication, null for a
guideline. [The FAQ](faq.md#where-do-the-ready-made-targets-come-from) has the figures and what is ours in them.

**`WaterProfile`** — built with `WaterProfileBuilder`, and the piece other calculators do not have:

```csharp
WaterAdjustedTarget AdjustFor(this PpmTarget target, WaterProfile water);
double EstimatedAlkalinity(this WaterProfile water);     // meq/L, from the cation surplus
double GeneralHardness(this WaterProfile water);          // °dH
double CarbonateHardness(this WaterProfile water);        // °dH
ConductivityEstimate EstimateConductivity(this WaterProfile water);
Ppm AsPpm(this WaterProfile water, double liters = 1);     // the water as a Ppm, to add to a recipe
```

**`WaterAdjustedTarget(PpmTarget Target, IReadOnlyList<NutrientExcess> Excesses)`**, with `HasExcesses`.
Pass `Target` to the optimizer. Read `Excesses` — each is
`NutrientExcess(string Element, double InWater, double Target)` with `Overshoot` — because fertilizer only
adds, and an element the water oversupplies is a thing no recipe can fix.

**`WaterPreset`** — four shapes of real water (`SoftLowAlkalinity`, `CalciumBicarbonateModerate`,
`CalciumBicarbonateHard`, `SodiumExchangeSoftened`, and `All`), each with `Id`, `Label`, its per-element
proportions, `NominalMicroSiemensPerCm` and `ToProfile(scale)`.
**`WaterEstimator.Estimate(WaterPreset preset, double microSiemensPerCm, double? generalHardness = null,
double? carbonateHardness = null)`** scales a preset until its computed conductivity matches a meter
reading. It returns a `WaterEstimate` — `Profile`, `MicroSiemensPerCm`, `RequestedMicroSiemensPerCm`,
`RelativeError`, `Feasible` — which you read rather than construct; its constructor is internal.

`Feasible` is false in either direction: when a hardness already accounts for more conductivity than the
meter saw, and when the reading is higher than the preset reaches at full scale. Both mean the readings do
not describe one water, which is worth saying rather than returning arithmetic.

## Salts

**`Fertilizer`** is built with `FertilizerBuilder`: `AddName`, `AddType`, then one `Add…` per nutrient
form — `AddNo3`, `AddNh4`, `AddNh2`, `AddP`, `AddK`, `AddCaNonChelated`, `AddCaEdta`, `AddMgNonChelated`,
`AddS`, the micronutrients and their chelates — then `AddWeight` and `Build()`. The chelated and
non-chelated forms are separate members on purpose: a chelate behaves differently and the library will not
guess which you meant. `Report()` and `GetNutrientSummary()` describe one in words, and `IsMicro()` says whether it carries
a micronutrient, which is what puts it among the micro salts.

**`Fertilizer.Price`** is what `AddPrice` was given, for a unit of weight, and null when it was not called: 1 is a price like any
other. The optimizer looks for the cheapest mix when every salt it is given has one and for the lightest
otherwise. `RecipeFinder` does not look at prices.

**`FertilizerCollectionBuilder`** holds the built-in catalogue, one method per salt. `All()` adds the whole of
it, 39 salts; the preset bundles search 34 of them.

```csharp
IReadOnlyList<Fertilizer> shelf = new FertilizerCollectionBuilder()
    .CalciumNitrateGreenhouse()     // the bag: 14.4% nitrate N, 1.1% ammonium N, 19% Ca
    .PotassiumNitrate().Mkp().MagnesiumSulfate().Sop()
    .IronDtpa()                     // 11.6% Fe; IronEddha() is 6%, IronEdta() 13%
    .Build();
```

- **Two calcium nitrates.** `CalciumNitrateTetrahydrate()` is the pure salt, 11.9% N and 17% Ca. A bag from a
  garden or greenhouse supplier is almost always the other one.
- **Phosphoric acid** comes as `PhosphoricAcid75()`, `PhosphoricAcid85()` and the anhydrous
  `PhosphoricAcid()`. The weight is of the liquid you pour, in grams.
- **Labels, not formulas**, are the source for the bag of calcium nitrate, Fe-DTPA and Fe-EDDHA. Other brands
  differ: compare the percentage in the salt's name with your bag. No sodium is recorded for Fe-DTPA and
  Fe-EDDHA, because the source gives no figure; the four EDTA chelates do carry theirs.

**`Fertilizer.CatalogueId`** is the permanent id of a built-in salt, `potassium-nitrate`, or of a
`FertilizerDefinition`, and null for one you described in any other way. Store that in a link or a file: `Name` is wording and changes, `RefId` is new on every
build.

**`ChemicalFormula`** derives the percentages instead of trusting typed ones:

```csharp
static bool TryParse(string? text, out ChemicalFormula? formula, out FormulaProblem? problem);
double MolarMass { get; }
double PercentOf(string symbol);
double NitratePercent, AmmoniumPercent, AmidePercent { get; }
IReadOnlyDictionary<string, int> Atoms { get; }
```

Accepts plain and Unicode subscripts, bracketed groups, and hydrates joined by `*`, `·`, `×` or `.`.
**`FormulaProblem(FormulaProblemKind Kind, string Message, string? Value, int? Position)`** names the
failure rather than only describing it, so a caller can write its own sentence in its own language. Formulas
longer than `ChemicalFormula.MaxLength` (200 characters, a guideline rather than a chemical limit) are refused.

**`FormulaComposition`** — `TryCreate(name, formula, type, out Fertilizer?, out FormulaProblem?)`,
`SuggestTank(formula)`, and `LooksChelated(formula)`. The last one matters: iron EDTA parses fine and
yields 7.6% nitrogen that is holding the metal rather than feeding the plant, and a formula cannot tell the
two apart.

### From the label

**`FertilizerDefinition`** is a fertilizer as its label has it, in elements or in oxides. **`FertilizerCatalog`** keeps lists
of them in a file, described in [fertilizer-format.md](fertilizer-format.md).

```csharp
FertilizerDefinition feed = new()
{
    Id = "tomato-feed",
    Name = "Tomato feed",
    Label =
    [
        new("N-NO3", LabelBasis.Element, 4),
        new("P", LabelBasis.Oxide, 18),                  // P2O5
        new("K", LabelBasis.Oxide, 38),                  // K2O
        new("Fe", LabelBasis.Element, 0.4, "DTPA"),
    ],
};

IReadOnlyList<FertilizerProblem> problems = feed.Check();   // errors first, then warnings
Fertilizer salt = feed.ToFertilizer();                      // throws if there is an error

static IReadOnlyList<FertilizerDefinition> FertilizerCatalog.BuiltIn { get; }
static FertilizerFile FertilizerCatalog.Read(string json);                       // never throws for a bad file
static string FertilizerCatalog.Write(IReadOnlyList<FertilizerDefinition> fertilizers);
static IReadOnlyList<FertilizerProblem> FertilizerCatalog.Check(IReadOnlyList<FertilizerDefinition> fertilizers);
static IReadOnlyList<Fertilizer> FertilizerCatalog.ToFertilizers(IReadOnlyList<FertilizerDefinition> fertilizers);
```

`FertilizerProblem` has a `Kind` to write your own sentence for, `IsError`, the `Value` it is about, and in a list the `Item`.

## Acid

```csharp
static AcidPlan Calculate(
    double alkalinityMilliequivalentsPerLiter, double waterPh, double targetPh, Acid acid, double liters);
static double BicarbonateFraction(double ph);
```

`Acid.All` holds six — nitric, phosphoric and sulfuric at two strengths each — each with `Id`, `Label`,
`Kind` (an `AcidKind`), `PercentByWeight`, `DensityGramsPerMilliliter`, `EquivalentWeight`,
`EquivalentsPerLiter`, `NutrientSymbol` and `MilligramsOfNutrientPerMilliequivalent`. **`AcidPlan`** gives `MilliequivalentsPerLiter`,
`Milliliters`, `NutrientSymbol`, `NutrientPpm` and `RemainingBicarbonate`, the meq/L that still conduct afterwards.

The dose is less than the alkalinity, and that is the point: worked from the carbonate equilibrium, at pH
5.8 about three quarters needs neutralising, where the rule of thumb says all of it. Subtract
`NutrientPpm` from the target as you would the water — an acid's nitrogen is in the reservoir exactly as
the water's is.

## Concentrates

```csharp
static ConcentratePlan AsConcentrate(this Solution solution, double concentrateLiters, SolubilityTable? solubility = null);
```

**`ConcentratePlan`** — `TankA`, `TankB`, `Tanks`, `ConcentrateLiters`, `WorkingLiters`,
`DilutionRatio`, `MillilitersPerLiter`, `MaxDilutionRatio`, `Warnings`, `HasWarnings`,
`HasPrecipitationRisk`, `ExceedsSolubility`, and `UnknownSolubility`.

That last one is the honest part: a salt with no published figure is named there rather than assumed to be
fine, so `MaxDilutionRatio` excludes it and the real ceiling may be lower than it looks.

**`ConcentrateTank(ConcentrateType Tank, IReadOnlyList<ConcentrateComponent> Components)`** —
`TotalGrams`, `TotalGramsPerLiter`, `SaturationFraction`, `IsSaturated`, `IsEmpty`. Each
**`ConcentrateComponent`** carries its `Fertilizer`, `Grams`, `GramsPerLiter`, `SolubilityLimit` and
`ExceedsSolubility`.

**`ConcentrateWarning(ConcentrateWarningKind Kind, ConcentrateType Tank, IReadOnlyList<string> Fertilizers, string Message, double? Actual, double? Allowed)`**.
Four kinds: `PrecipitationRisk`, `SolubilityExceeded`, `TankSaturated`, `TankInferred`. `Message` is prose
for a log; `Actual` and `Allowed` carry the two figures so an application can write the sentence in the
reader's language.

## Grouping and settings

**`ElementGroups`** — `Macro` (six), `Micro` (eight), `CounterIons` (Cl and Na), `All` (sixteen). Use these
rather than writing the lists out; they are what the app's grids iterate.

**`SolutionFinderSettings`**, from `SolutionFinderSettingsBuilder`, is for `IFertilizerOptimizer.Optimize`. The `Find…`
methods have their own, which want every element exactly. An element counts only if the settings give it a precision,
`AddN(1)`; without one it is free, whatever the target says. `RangeFactor` is for all of them together, and the looser of the
two decides. It defaults to **1, which is the tightest it goes** — an exact equality — and a value above 1 is rejected. So a
short shelf that "cannot" solve is usually over-constrained rather than short of an element, and the way to loosen it is to
*lower* the factor: [an example](examples.md#your-own-shelf-instead-of-the-catalogue).

One nuance worth having: an element with a precision that the target does not mention is held at zero, the same as with
`Ca=0`. `FindMacroSolutions` does that to N, P, K, Ca, Mg and Cl, and leaves only sulfur free when it is not mentioned.
`RecipeFinder` leaves free whatever is not mentioned.

**`BundleGenerationSettings.MaxBundles`** caps how many subsets of your shelf are tried, 64 unless set.

## What is not API

Everything public is meant to be used, and stays until 2.0: the build compares it with the last release. Classes and records
cannot be derived from, and a new member can be added to any of them. Text for people, `Message` and the reports, may be
reworded at any time.

**Folder names are not namespaces here**: the files under `Presets/` and `Optimization/Contracts/` declare `namespace
SYT.NPKTools` and `namespace SYT.NPKTools.Optimization`, so a `<see cref="..."/>` written from the folder
path will not compile.
