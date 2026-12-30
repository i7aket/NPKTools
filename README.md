# SYT.NPKTools

<img src="https://raw.githubusercontent.com/i7aket/NPKTools/main/assets/logo.png" alt="NPKTools logo" width="200"/>

[![CI](https://github.com/i7aket/NPKTools/actions/workflows/ci.yml/badge.svg)](https://github.com/i7aket/NPKTools/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/SYT.NPKTools.svg)](https://www.nuget.org/packages/SYT.NPKTools/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/i7aket/NPKTools/blob/main/LICENSE)

Fertilizer nutrient management for .NET. Give it a target nutrient profile in ppm and the fertilizers
you have, and it works out how much of each to use by solving the mix as a linear program. It also
calculates the ppm of a mixture you already have.

Targets **.NET 10**. No dependencies and nothing native, so the whole pipeline runs server-side or in
the browser under WebAssembly.

```bash
dotnet add package SYT.NPKTools
```

**Documentation:** [worked examples](docs/examples.md) (every one of them a test) ·
[API reference](docs/api-reference.md) · [architecture](docs/architecture.md) ·
[FAQ](docs/faq.md) · [on your page](docs/embed.md) · [the site](docs/site.md) · [contributing](CONTRIBUTING.md)

> **This is `1.0.0-preview.5`.** It supersedes the `NPKTools.*` packages, which are no longer
> updated. If you are coming from those, see [Migrating from NPKTools 1.x](#migrating-from-npktools-1x).

## Quick start

Nothing to configure and nothing else to install. Say what you want in the tank and which bags you have:

```csharp
using SYT.NPKTools;
using SYT.NPKTools.Fertilizers;
using SYT.NPKTools.Nutrients;
using SYT.NPKTools.Recipes;

// Elements in ppm, separated by spaces or commas; L is the water volume in liters.
PpmTarget target = NpkTools.CreateTargetParser().Parse(
    "N=150 P=50 K=210 Ca=160 Mg=50 Fe=1.4 Mn=0.55 Zn=0.33 B=0.33 Cu=0.05 Mo=0.05 L=100");

IReadOnlyList<Fertilizer> shelf = new FertilizerCollectionBuilder()
    .CalciumNitrateGreenhouse().PotassiumNitrate().Mkp().MagnesiumSulfate().Sop().Mag()
    .IronEdta().ManganeseSulfate().ZincSulfate().CopperSulfate().BoricAcid().SodiumMolybdate()
    .Build();

RecipeResult result = RecipeFinder.Find(new RecipeRequest { Target = target, Fertilizers = shelf });

// The recipe to mix comes first. There is none if nothing on the shelf helps, or nothing is needed.
if (result.Recipes.Count > 0)
{
    Recipe recipe = result.Recipes[0];
    Console.WriteLine($"{recipe.Status}, {recipe.Warnings.Count} warnings");
    foreach (Fertilizer salt in recipe.Mix)
    {
        Console.WriteLine($"{salt.Weight.Value,7:F3} g  {salt.Name.Value}");
    }
}
```

```
Exact, 0 warnings
 84.210 g  Calcium Nitrate, Greenhouse Grade (15.5% N, 19% Ca)
 21.967 g  Potassium Dihydrogen Phosphate (MKP)
 33.572 g  Magnesium Sulfate Heptahydrate (MGS)
 32.732 g  Potassium Sulfate (SOP)
 17.823 g  Magnesium Nitrate Hexahydrate (MAG)
  1.056 g  EDTA Fe13%
  0.169 g  Manganese Sulfate Monohydrate
  0.091 g  Zinc Sulfate Monohydrate
  0.020 g  Copper Sulfate Pentahydrate
  0.189 g  Boric Acid
  0.013 g  Sodium Molybdate Dihydrate
```

That is the shelf and the target the [calculator](#the-calculator-app) opens with. Two things to know:

- **Sulfur is not in the target on purpose.** What you leave out is "auto": it comes along with the magnesium and the
  potassium, here 104 ppm, and `recipe.Elements` shows it. `S=0` keeps out all five sulfates on this shelf, and with
  them manganese, zinc and copper, which nothing else here brings. The recipe is then `Approximate` with no warnings,
  and `result.Unsupplied` names the three.
- **When the salts cannot reach the target**, you get the closest mix, marked `Approximate`, and how far off each element
  is. Read `recipe.Warnings` either way: they name toxic amounts of a micronutrient. Ammonium, urea and chloride are kept
  within [limits](docs/api-reference.md#safety-limits) for you.

No figures of your own yet? `TargetPreset` has four [ready-made targets](docs/faq.md#where-do-the-ready-made-targets-come-from),
and says which of them have a source: `parser.Parse($"{TargetPreset.Tomato.Elements} L=100")`.

## The search over preset bundles

The older search takes no shelf. It tries the bundles of the [preset catalogue](#the-preset-catalogue), macro and micro
apart, returns every one that meets the target exactly, and nothing when none does. The sections below use these:

```csharp
IPpmTargetParser parser = NpkTools.CreateTargetParser();
IFertilizerOptimizationService optimizer = NpkTools.CreateOptimizationService();
IPpmCalculationService calculator = NpkTools.CreatePpmCalculator();

PpmTarget target = parser.Parse("N=150 P=50 K=200 Ca=100 Mg=50 S=60 L=100");
FertilizerSolutions result = optimizer.FindSolutions(target);

foreach (Solution solution in result.Macro)
{
    // A Solution is an IReadOnlyList<Fertilizer>, so it can be measured directly.
    Console.WriteLine(calculator.CalculatePpm(solution, solution.WaterLiters).Report());
}
```

A target that names sulfur is met on sulfur too. One that does not leaves sulfur open, and any other macronutrient it
does not name is kept at zero. With a few salts of your own, naming all six rarely has an answer: leave sulfur out.

`FindMacroSolutions`, `FindMicroSolutions` and `FindSolutions` return empty sets rather than `null`
when nothing satisfies the target, so the loops above need no null check. When the set is empty because the
water already covers the target, its `NothingToAdd` is true. Each search answers for its own elements: after
`FindMacroSolutions` it says nothing about iron.

A macro search solves 18 linear programs in sequence, one per bundle, so pass a token if you need to bail out:

```csharp
using CancellationTokenSource cts = new(TimeSpan.FromSeconds(5));
Solutions solutions = optimizer.FindMacroSolutions(target, cts.Token);
```

## Account for your source water

Tap and well water is rarely blank, and whatever it carries is added on top of everything the
fertilizers contribute. `RecipeFinder` deducts it for you: put the profile in `RecipeRequest.Water`.
For the older search do it yourself, before optimizing:

```csharp
WaterProfile tap = new WaterProfileBuilder()
    .AddCa(45).AddMg(15).AddS(20).AddNa(25).AddCl(30).AddNitrate(6)
    .Build();

WaterAdjustedTarget adjusted = target.AdjustFor(tap);
Solutions solutions = optimizer.FindMacroSolutions(adjusted.Target);
```

This is not a refinement. On the water above, a mix calculated against the raw target overshoots
**calcium by 45%**, magnesium by 30% and sulfur by 33% — because the water supplies that much again on
top. Deducting first lands every element exactly on target:

| Element | Target | From mix | From water | Total | Deviation |
| --- | --- | --- | --- | --- | --- |
| Ca | 100 | 55 | 45 | 100 | 0% |
| Mg | 50 | 35 | 15 | 50 | 0% |
| S | 60 | 40 | 20 | 60 | 0% |

Use `WaterProfile.Pure` for reverse osmosis, distilled or rain water; it leaves the target untouched.

If the water already supplies more of something than you asked for, that element is reported rather
than silently truncated — fertilizer only adds, so no mix can bring it down:

```csharp
foreach (NutrientExcess excess in adjusted.Excesses)
{
    Console.WriteLine($"{excess.Element}: water has {excess.InWater}, target {excess.Target}");
}
```

The remedies are outside the calculation — raise the target, or dilute the source water — which is why
this surfaces instead of being hidden. `adjusted.Target` is an ordinary `PpmTarget`, so nothing
downstream needs to know water was involved.

## Judge the mix, not just compute it

Absolute ppm figures say how strong a solution is; the ratios say what it will do.

```csharp
NutrientRatios ratios = calculator.CalculatePpm(mix, mix.WaterLiters).Ratios();

Console.WriteLine($"NO3:NH4 {ratios.NitrateToAmmonium}");   // pH drift at the root
Console.WriteLine($"K:Ca    {ratios.PotassiumToCalcium}");  // these compete for uptake
Console.WriteLine($"Ca:Mg   {ratios.CalciumToMagnesium}");
```

`NitrateToAmmonium` is the one to watch most closely, because it predicts pH movement rather than
nutrition: ammonium uptake acidifies the root zone, nitrate uptake alkalizes it. A ratio whose
denominator is zero is `null` rather than zero or infinity — a nitrate-only mix is the everyday case,
and reporting `0` or `∞` for it would mislead.

To see which salt supplied what:

```csharp
foreach (FertilizerContribution part in mix.Breakdown(calculator))
{
    Console.WriteLine($"{part.Fertilizer.Name.Value}: S {part.Contribution.Sulfur.Value:F1} ppm");
}
```

This answers what a bare recipe cannot — which salt is responsible for the sulfur you did not ask for. Here is the first
recipe for the target above with `S=60` left out, `N=150 P=50 K=200 Ca=100 Mg=50 L=100`:

```
salt                                     g      N      P      K     Ca     Mg      S
Calcium Nitrate Tetrahydrate          58.9   69.9    0.0    0.0  100.0    0.0    0.0
Potassium Nitrate                     35.4   49.0    0.0  136.9    0.0    0.0    0.0
Magnesium Sulfate Heptahydrate        23.4    0.0    0.0    0.0    0.0   23.0   30.4
Potassium Dihydrogen Phosphate        22.0    0.0   50.0   63.1    0.0    0.0    0.0
Magnesium Nitrate Hexahydrate         28.4   31.1    0.0    0.0    0.0   27.0    0.0
```

Every salt brings a counter-ion along with the nutrient you wanted, so an unrequested element is rarely
a mistake — it is the price of the element next to it. Contributions are measured through the same
calculator as the whole mix, so the parts always sum to the total.

## mM and meq/L, and what the charge balance tells you

Ppm is a mass unit, so it flatters the light elements. 40 ppm of calcium and 40 ppm of magnesium look
alike and are not: 1.00 mM against 1.65 mM, two-thirds again as many magnesium ions. Every published
formulation — Steiner, Hoagland, the Dutch advisory tables — is stated in mM for that reason, so working
from a paper recipe means converting.

```csharp
MolarProfile mM = ppm.AsMillimolar();     // all 16 elements, plus the three nitrogen forms
IonBalance ions = ppm.IonBalance();       // charge, in milliequivalents per litre
```

```
element    ppm      mM     meq/L
NO3-N    150.0   10.71   10.71
P         50.0    1.61    1.61
K        210.0    5.37    5.37
Ca       160.0    3.99    7.98
Mg        50.0    2.06    4.11
S         65.0    2.03    4.05

cations 17.47  anions 16.38  total 33.85 meq/L
```

**The gap between the two sides is not an error.** Every salt is electrically neutral, so a recipe of
nothing but salts balances exactly — and where it does not, the gap is the acid or base the recipe itself
contributes. `AcidEquivalents` is that number, in meq/L of H⁺:

| salt | AcidEquivalents | why |
| --- | --- | --- |
| monopotassium phosphate | 0.00 | K⁺ against H₂PO₄⁻, one charge each |
| phosphoric acid | **+10.20** | supplies H₂PO₄⁻ with a proton, not a metal |
| dipotassium phosphate | **−5.74** | two K⁺ against HPO₄²⁻, which takes up a proton at working pH |

Positive means the recipe pulls pH down by itself, so less pH-down is needed than the water's alkalinity
alone suggests. Negative means it pushes pH up. Across the preset bundles, fourteen of the seventeen
macro salts come out at exactly zero; the three that do not are precisely the three with acid-base
character.

### Your water's alkalinity, for free

`water.AsPpm()` runs a source-water analysis through the same tools, and there the charge balance measures
something a recipe's cannot. Real water is electrically neutral, but the ion that usually balances it —
bicarbonate — is not one of the sixteen nutrients and so has nowhere to be entered. The cation surplus left
over is therefore a measurement of it, not an error:

```csharp
WaterProfile tap = new WaterProfileBuilder()
    .AddCa(45).AddMg(12).AddS(18).AddNa(20).AddCl(25)
    .Build();

double meq = tap.EstimatedAlkalinity();                       // 2.27 meq/L
Console.WriteLine($"{meq * 61:F0} ppm HCO3-");                // 139
Console.WriteLine($"{meq * 50:F0} ppm as CaCO3");             // 114 — how water reports usually state it

// the water's own EC, bicarbonate included
Console.WriteLine(tap.EstimateConductivity()
    .MicroSiemensPerCm.ToString("F0"));                       // 454 µS/cm
```

Use `water.EstimateConductivity()` rather than `water.AsPpm().EstimateConductivity()` — the second is for a
finished feed: it leaves bicarbonate out and reads 319 against 454. Inferring the bicarbonate is only
defensible here: in a water analysis the cation surplus *is* the alkalinity, whereas in a recipe the same
gap is the salts' own acid-base character and has nothing to do with bicarbonate.

That is also the acid needed per litre to neutralise the water, which is why it is worth surfacing: hard
water pushes root-zone pH up all season if it is not accounted for. And the water's own EC is the quickest
check that an analysis was typed in correctly — compare it with the meter reading you already have.

Micronutrients are left out of the charge figures on purpose. Iron may be Fe²⁺ or Fe³⁺ and in chelated
form the complex is an anion rather than a cation, so a charge for it would be a guess — and at under
5 ppm in total they would move the balance by less than 0.1 meq/L against a typical 25–30. Boron and
silicon are excluded for a firmer reason: as boric and silicic acid they are undissociated at
nutrient-solution pH and carry no charge at all. Urea likewise contributes nitrogen in mM and nothing in
meq, because it is a neutral molecule.

Phosphorus is counted as H₂PO₄⁻ at one charge, the dominant species between pH 5.5 and 6.5 where these
solutions are run. Above pH 7.2 half of it is HPO₄²⁻. This library does not model pH, so the assumption
is stated rather than computed — and it is what makes the acid-base figures above come out in whole
protons.

## Predict what the EC meter will say

EC is the number a grower actually measures, so predicting it is what connects a calculated recipe to the
meter in the reservoir.

```csharp
ConductivityEstimate ec = ppm.EstimateConductivity();

Console.WriteLine($"{ec.MilliSiemensPerCm:F2} mS/cm");   // 1.82
Console.WriteLine($"{ec.AsTdsPpm(500):F0} ppm TDS");     // 908 on a 500-scale meter
```

**Include the source water, or the number is not the reservoir's.** Every analysis here describes the
profile it is handed, so a mix's own ppm answers a question nobody asked — what the salts would read in
pure water. On a hard supply that is a fifth low:

```csharp
Ppm salts = calculator.CalculatePpm(mix, mix.WaterLiters);

// what is actually in the reservoir
Ppm tank = salts.Plus(tap);
ConductivityEstimate ec = tank.EstimateConductivity(tap.EstimatedAlkalinity());
```

| what you measure | mS/cm |
| --- | --- |
| the salts alone | 1.61 |
| salts + the water's nutrients | 1.89 |
| **+ the water's bicarbonate — what the meter shows** | **1.97** |

`Plus` exists because composing the two by hand is easy to get wrong: it is a nutrient at a time, and
forgetting that nitrogen has three forms drops the ammonium silently. That mistake was made while writing
this documentation, which is why there is now a method and a test for it.

The bicarbonate is a separate argument rather than part of the profile because HCO₃⁻ is not a plant
nutrient — it belongs in no `Ppm`. It still conducts, and in tap water it carries most of the negative
charge. Acid removes most of it, so for an acidified reservoir pass what is left, and count the nutrient the
acid brought. `acid` here is the `AcidPlan` from `AcidDose.Calculate`, for nitric acid:

```csharp
Ppm acidified = tank.Plus(new WaterProfileBuilder().AddNitrate(acid.NutrientPpm).Build());
ConductivityEstimate ec = acidified.EstimateConductivity(acid.RemainingBicarbonate);
```

It is computed the way conductivity works — each ion's own molar conductivity times how much of it there
is — not by scaling total dissolved solids. That distinction is not academic: a mole of
sulfate conducts more than twice what a mole of dihydrogen phosphate does, so two solutions of identical
ppm can read differently, and a single factor cannot know which one it was handed.

Which also means you can see what is driving the reading:

```
ion       µS/cm   share
NO3         765   34.2%
Ca          475   21.3%
K           395   17.7%
SO4         324   14.5%
Mg          218    9.8%
H2PO4        58    2.6%
```

**How accurate.** Take it as give or take 10%, and never add salt to reach it. The estimate has two parts, and
`Correction` is their product.

The first is the interaction between ions: they get in each other's way as they crowd, so the raw sum,
`IdealMicroSiemensPerCm`, is exact only for infinitely dilute water. Its one coefficient comes from the certified
KCl conductivity standards at 25 °C, the solutions meters are calibrated against:

| KCl | ideal sum | first part alone | certified | error |
| --- | --- | --- | --- | --- |
| 0.001 M | 150 | 147 | 147 | **+0.1%** |
| 0.01 M | 1498 | 1416 | 1412 | **+0.3%** |
| 0.1 M | 14980 | 12375 | 12880 | −3.9% |

For plain water that is the whole model, and `water.EstimateConductivity()` stops there.

A feed also holds calcium, magnesium and sulfate, and still comes out about 12% high, probably because these pair up
and carry less current. So `ppm.EstimateConductivity()` also multiplies by `FinishedSolutionFactor`, **0.89**. It was
chosen on the six greenhouse solutions in a [Wageningen thesis](https://edepot.wur.nl/121235):

| solution | EC in the source, mS/cm | without the factor | estimate | error |
| --- | --- | --- | --- | --- |
| peaty substrates, mean of analyses (table 1.4) | 2.3 | 2.56 | 2.28 | −1% |
| rock wool, tomato, recommended (table 1.4) | 4.0 | 4.38 | 3.90 | −2% |
| rock wool, rose, recommended (table 1.4) | 2.2 | 2.46 | 2.19 | −1% |
| tomato, recirculated (chapter 4) | 3.0 | 3.34 | 2.97 | −1% |
| tomato, feed (chapter 6) | 1.7 | 2.05 | 1.82 | +7% |
| cucumber, feed (chapter 5) | 1.7 | 1.88 | 1.67 | −2% |

What that table does not show:

- **Only the first row is a measurement.** The others are the EC the advice prints beside its recipe, to one decimal.
- **The factor was chosen on these same six rows.** The check on it is
  [Wageningen brochure 191](https://edepot.wur.nl/456342), pages 23–32: 34 advised solutions from 0.7 to 2.6 mS/cm
  that had no part in choosing it. 32 come within 10% and the other two within 12%. Those EC figures are advice too,
  and rough: the brochure gives one and the same solution as 1.7 for cucumber and 1.5 for melon.
- **Some ammonium is assumed.** The source has it as "below 0.5 mmol/L" for the two recommended solutions, and 0.5 was
  used. It names none for the cucumber feed, and 1 mmol/L was added to balance the charges; without it the row reads
  −5%.
- **Outside that range it drifts.** Two soil solutions in table 1.4 read 14% high at 0.6 mS/cm and 21% high at 6.5.
- **No recipe from this library has been mixed and measured** to check the factor.

**Check `IsWithinValidatedRange` if you might be measuring something strong.** It is false above an ionic strength of
0.06 M, just past the strongest solution in the table. A working feed sits near 0.025, but the same feed in a 1:100
tank is near 2.5. The estimate stays monotonic there, so more salt always reads as more conductivity, but it runs
increasingly high and should be treated as an ordering rather than a measurement.

**Urea reads as pure water.** 150 ppm of nitrogen as urea gives an EC of exactly 0, because an uncharged
molecule carries no current. That is not a bug to work around; it is the reason EC is a poor proxy for feed
strength whenever urea is in the mix, and worth knowing before trusting a meter to tell you how strong a
solution is.

## Use the salts you already have

The preset catalogue offers eighteen macro bundles and therefore several recipes to compare. Someone
working from their own shelf used to get one, because one list of salts is one bundle. Now the bundles
are generated:

```csharp
IReadOnlyList<Fertilizer> shelf = new FertilizerCollectionBuilder()
    .CalciumNitrateGreenhouse().PotassiumNitrate().MagnesiumSulfate().Mkp().Sop().Mag()
    .Build();

// No sulfur in this target: with S=60 these six salts have no exact mix, and the list is empty.
PpmTarget target = parser.Parse("N=150 P=50 K=200 Ca=100 Mg=50 L=100");

IFertilizerOptimizationService service = NpkTools.CreateOptimizationService(shelf);
Solutions recipes = service.FindMacroSolutions(target);   // two, not one
```

The first bundle holds everything on the shelf; each of the others leaves out one salt. That is the
whole rule, and it is the one that measured best — alternatives can only come from taking something
away, because handing the optimizer more salts than it needs yields the same best mix again. Removing
one forces the linear program to route around it, which is both a different recipe and the question a
grower actually asks: *what does this look like without the MKP?*

Two bags of one salt under two names count as one salt. The recipe uses the first and lists the other in
`recipe.Substitutes`, with the weight that would replace it. "Same" is exact — every declared percentage and
the price — so a bag whose label rounds differently is a salt of its own.

Measured against the hand-written catalogue on three macro targets, counting distinct recipes returned. That was up to
preview.4, when the search ran a second time without the sulfur target, so today there are fewer:

| bundle strategy | distinct recipes |
| --- | --- |
| one source per element, cross product | 5 |
| hand-written catalogue (18 bundles) | 19 |
| **hold one out** | **21** |
| hold out pairs and triples as well | 21 |

Holding out pairs adds nothing, because a smaller subset either reproduces a recipe already found or
solves nothing at all. Building bundles up from per-element choices does badly for a reason worth
knowing: six simultaneous element targets need at least six salts to satisfy at non-negative weights, and
a bundle assembled as one-source-per-element rarely has that many once the overlaps collapse.

To see what generation could not do, ask the repository rather than the service:

```csharp
CustomFertilizerBundleRepository bundles = NpkTools.CreateBundleRepository(shelf);

if (!bundles.MacroGeneration.IsComplete)
{
    // ["Mg"] — no salt on the shelf supplies magnesium, so no bundle can meet a magnesium target
    Console.WriteLine(string.Join(", ", bundles.MacroGeneration.UncoveredElements));
}

// Salts that carry nothing any target can ask for — table salt is the honest example
Console.WriteLine(string.Join(", ", bundles.UnusableSalts));
```

This matters more than it looks. Without it a missing magnesium source shows up as "no solutions", which
sends someone hunting through their shelf for a mistake that is not there.

Macro and micro are split the way the preset catalogue splits them: carrying any micronutrient makes a
salt a micro salt, even when it also carries a macro element. Iron sulfate's sulfur is incidental —
dosing it to meet a sulfur target would mean iron at a hundred times the intended rate.

Labelling a recipe is a set difference against the first bundle:

```csharp
string omitted = bundles.Macro()[0].Except(chosenBundle).Single().Name.Value;   // "without the SOP"
```

## Mix once a month, not every watering

Weighing six salts every time you water is what stops people using a calculated recipe. A concentrate
solves that, and the two tanks exist for a chemical reason: calcium sulfate and the higher calcium
phosphates are barely soluble, so what stays dissolved at working strength falls out of solution at
100×.

```csharp
ConcentratePlan plan = mix.AsConcentrate(concentrateLiters: 1);

Console.WriteLine($"1:{plan.DilutionRatio:F0}");          // 1:100
Console.WriteLine($"{plan.MillilitresPerLiter:F0} ml");   // 10 ml of each tank per liter

foreach (ConcentrateComponent c in plan.TankA.Components)
{
    Console.WriteLine($"{c.Fertilizer.Name.Value}: {c.Grams:F1} g ({c.GramsPerLiter:F1} g/L)");
}
```

The whole recipe's salt goes into the smaller volume, so a 100-liter recipe concentrated into 1 liter is
1:100. Concentrating changes how much water the salt goes into, never how much salt is needed — the
weights are the working recipe's weights, which is why the finished solution still lands on target:

```
=== working mix, 100 L ===
  Calcium Nitrate, Pure Tetrahydrate (11.9% N, 17% Ca)  67.76 g  tank A
  Potassium Nitrate                             37.98 g  tank A
  Magnesium Sulfate Heptahydrate (MGS)          36.13 g  tank B
  Ammonium Nitrate                               4.08 g  tank A
  Potassium Dihydrogen Phosphate (MKP)          21.97 g  tank B
  Magnesium Nitrate Hexahydrate (MAG)            2.50 g  tank A

=== concentrate, 1 L per tank -> 1:100 ===
dose: 10.0 ml of A + 10.0 ml of B per liter

TANK A  (112.3 g/L total)
TANK B  (58.1 g/L total)
```

Each salt's tank comes from its own `ConcentrateType`, which the preset catalogue already carries. A
custom salt has none unless you set one, so a tank is inferred from its composition and the inference is
reported in `Warnings` — guessing silently is how someone's own sulfate ends up next to calcium.

`GramsPerLiter` is the figure to check against a salt's solubility. A recipe that dissolves happily at
working strength can be impossible at 100×, and that limit binds per salt long before the tank total
does.

Both tanks go into the same reservoir, so two of them must fit in it: `AsConcentrate` refuses a tank
larger than half the working volume.

**On the precipitation check.** `HasPrecipitationRisk` flags calcium from any salt meeting sulfate or
phosphate from *another* salt in the same tank, once there is more of the pair than pure water holds: a
saturated gypsum solution is 14.8 mmol/L of each ion, and dibasic calcium phosphate 1.0 mmol/L (both from
[Seidell, *Solubilities of Inorganic and Organic Compounds*, 1919](https://archive.org/details/solubilinorganic00seidrich)).
Monocalcium phosphate by itself is not flagged, because it is one compound. Beside a sulfate or another
phosphate it is: its calcium is ordinary calcium once dissolved.

Read a flag as "probably". Strong nitrates keep several times more gypsum in solution, and an acid tank
more calcium phosphate, so the line is a cautious one; the library models neither pH nor ionic strength.

### Will it actually dissolve?

The other way a concentrate fails is simpler: there is more salt than the water can hold.

```csharp
ConcentratePlan plan = mix.AsConcentrate(concentrateLiters: 1);

if (plan.ExceedsSolubility)
{
    Console.WriteLine($"too strong — go no further than 1:{plan.MaxDilutionRatio:F0}");
}
```

Two checks run, and they catch different mistakes:

- **One salt past its own limit.** It will probably not dissolve — arithmetic against a published figure,
  which moves with temperature and with what else is in the tank. Monocalcium phosphate
  at 18 g/L is the one that bites first in practice, against potassium nitrate's 316 and calcium nitrate's
  1290.
- **The tank saturated as a whole.** `SaturationFraction` adds each salt's share of its own limit; above 1
  the tank will probably not dissolve. Without this, four salts each at 40% of their limit pass individually and fail
  in the bucket, because they compete for the same water. It is a first-order screen — exact for a single
  salt, slightly optimistic for a mixture, since salts sharing an ion crowd each other out more than the
  sum suggests.

`MaxDilutionRatio` is the answer to "then how strong *can* I make it": a 1:1000 concentrate that cannot
dissolve may be fine at 1:600. Salts listed in `UnknownSolubility` are not part of that bound — there is no
figure to bound them with — so when that list is non-empty the ceiling is an optimistic one and the two must
be read together.

**On the basis of these figures**, because it is where they go wrong. Each is grams of the salt *as the
catalogue names it* — water of crystallisation included — per litre of water at 20 °C, and the source
"g per 100 mL" entry sits in a comment beside every value so it can be re-checked. Handbooks report a
hydrate two ways, as the hydrate or as the anhydrous salt inside it, and for magnesium sulfate those differ
by a factor of two. Every figure is pinned by test.

Three are on a stricter basis, grams per litre of *saturated solution*: magnesium nitrate hexahydrate 1010,
ferrous sulfate heptahydrate 468 and zinc sulfate monohydrate 545, worked from the mass percentages and
specific gravities in [Seidell, *Solubilities of Inorganic and Organic Compounds*, 1919](https://archive.org/details/solubilinorganic00seidrich). They
used to read 420, 256 and 350 and raised false alarms. A tank is measured by the volume it holds, so this is
the right comparison; the per-litre-of-water entries are too generous for the most soluble salts — ammonium
nitrate, dipotassium phosphate, urea — so leave headroom there.

**A salt with no published figure is reported, not assumed.** `SolubilityTable.Default` covers 24 of the
catalogue's 39 salts. The rest — calcium chloride hexahydrate, urea phosphate, manganese sulfate, the
chelates, sodium silicate and selenate, the nitrate micro salts — carry no entry, because the figures in circulation for
them disagree by more than the check would be worth. A chelate's solubility depends on the formulation; a
deliquescent hydrate's on which hydrate it actually is. Guessing would be worse than declining: a wrong
limit either blocks a tank that would have mixed or passes one that will not.

```csharp
foreach (string salt in plan.UnknownSolubility)
{
    Console.WriteLine($"{salt}: no figure, nothing checked");
}
```

For a salt of your own, take the figure off the bag:

```csharp
SolubilityTable table = SolubilityTable.Default.With("My Own Salt", gramsPerLitreAt20C: 320);
ConcentratePlan plan = mix.AsConcentrate(concentrateLiters: 1, table);
```

The figures are for 20 °C in pure water. Solubility rises steeply with temperature, so a cold garage is
the pessimistic case and a warm room the forgiving one.

## Dependency injection

Two ways, both supported. Pick by whether you would rather have one line or zero dependencies.

**Register the factory results yourself.** No extra package — `IServiceCollection` belongs to your
application, so this needs nothing from us:

```csharp
services.AddSingleton(NpkTools.CreateOptimizationService());
services.AddSingleton(NpkTools.CreatePpmCalculator());
services.AddSingleton(NpkTools.CreateTargetParser());
```

**Or take the optional extension package** and do it in one line:

```bash
dotnet add package SYT.NPKTools.DependencyInjection
```

```csharp
services.AddNpkTools();
```

That is the entire reason the second package exists: an `IServiceCollection` extension method requires
`Microsoft.Extensions.DependencyInjection.Abstractions`, and keeping it out of `SYT.NPKTools` is what
makes the main package dependency-free. The extension lives in the
`Microsoft.Extensions.DependencyInjection` namespace, so a typical `Program.cs` needs no extra `using`.

It also takes the solver, so substitution stays an argument rather than a registration order:

```csharp
services.AddNpkTools(new MyGlopSolver());
```

Singletons are correct either way: everything here is stateless, apart from the bundle repository's
immutable lazy cache.

The factory is a convenience over public constructors, not a requirement — you can always assemble the
graph yourself:

```csharp
using SYT.NPKTools;
using SYT.NPKTools.Optimization;

IFertilizerOptimizer adapter = new FertilizerOptimizationAdapter(
    new SimplexOptimizationSolver(),
    new OptimizationProblemMapper());

IFertilizerOptimizationService service =
    new FertilizerOptimizationService(adapter, new FertilizerBundleRepository());
```

## What's in the box

| Package | Dependencies | Take it if |
| --- | --- | --- |
| [`SYT.NPKTools`](https://www.nuget.org/packages/SYT.NPKTools/) | **none** | always |
| [`SYT.NPKTools.DependencyInjection`](https://www.nuget.org/packages/SYT.NPKTools.DependencyInjection/) | the above + `Microsoft.Extensions.DependencyInjection.Abstractions` | you want `services.AddNpkTools()` in one line |

`SYT.NPKTools` has **no dependencies at all**. Not "few" — none. There is nothing in it to conflict
with whatever versions your application already resolves, and nothing native, so it runs wherever .NET
runs.

| Namespace | Contents |
| --- | --- |
| `SYT.NPKTools` | `Solution`, `Solutions`, `FertilizerSolutions`, the preset catalogue and the `NpkTools` factory |
| `SYT.NPKTools.Fertilizers` | `Fertilizer`, its nutrient value objects and builders |
| `SYT.NPKTools.Catalog` | `FertilizerDefinition`, a fertilizer by its label, and `FertilizerCatalog`, which checks lists of them and keeps them in [a file](https://github.com/i7aket/NPKTools/blob/main/docs/fertilizer-format.md) |
| `SYT.NPKTools.Recipes` | `RecipeFinder`, its request and result, and `RecipeLimits` |
| `SYT.NPKTools.Nutrients` | `Ppm`, `PpmTarget`, `TargetPreset`, `WaterProfile`, `NutrientRatios`, `MolarProfile`, `IonBalance`, `ConductivityEstimate`, the ppm calculator and the target parser |
| `SYT.NPKTools.Concentrates` | `ConcentratePlan` and the A/B tank split |
| `SYT.NPKTools.Optimization` | The linear program, the solver, the mapper and the settings |

## Runs in the browser

Every part of this package is managed code, so parsing a target, optimizing the mix and reporting the
resulting ppm all work client-side under WebAssembly with no server round trip.

That is why the default solver is a managed simplex rather than Google OR-Tools. OR-Tools ships native
binaries only for linux-x64/arm64, osx-x64/arm64 and win-x64 — there is no `browser-wasm` build — so
anything depending on it is server-only. The problem is small enough that this costs nothing: a
macronutrient bundle is at most 16 variables and 7 range constraints, and a full preset search is 22
such problems.

The calculator below is this library running that way.

The library's own contribution to a download is **128 KB, or about 46 KB gzipped**. Everything else is
the .NET runtime: a minimal WebAssembly app came to roughly 1.1 MB gzipped in total, and a full Blazor
app with UI assets is naturally larger than that.

## The calculator app

`web/SYT.NPKTools.Calculator` is a Blazor WebAssembly app that puts the whole chain on one page: source
water in, deducted from the target, the salts you actually own, the recipes they make, and each recipe's
ppm-against-target, mM, meq/L, ratios, EC, TDS and A/B concentrate with solubility checked.

One recipe comes first, the lightest of the closest, with "Exact" or the largest miss beside it, and the others wait
behind a button. When the ticked salts cannot meet the target, the page names the one bag that would help most.
Whatever is too little for your scales goes into a stock bottle; [the questions](docs/faq.md#why-does-it-want-me-to-make-a-stock-bottle)
say what may share one and where that comes from.

It opens with six ordinary macronutrient salts, the greenhouse bag of calcium nitrate among them, and one
source of each micronutrient ticked. The rest of the catalogue, urea and potassium chloride included, is there to
tick. The starting target is one of four [ready-made ones](docs/faq.md#where-do-the-ready-made-targets-come-from), next to
Hoagland, Steiner and tomato. All of them come out exactly from those salts in pure water, micronutrients included.

```bash
dotnet run --project web/SYT.NPKTools.Calculator
```

It is a demonstration rather than a claim: there is no server, no backend and no `HttpClient`, so the
simplex genuinely runs in the browser. It is also not packed — `dotnet pack` across the solution emits
the libraries and nothing else. The site is a thin shell; the calculator itself is a package you can put on a page of your own:

```bash
dotnet add package SYT.NPKTools.Blazor --prerelease
```
```razor
@using SYT.NPKTools.Blazor
<link rel="stylesheet" href="_content/SYT.NPKTools.Blazor/npktools.css" />
<NpkCalculator @rendermode="RenderMode.InteractiveServer" />
```

[Three samples](samples/README.md) have it on Blazor Server, in WebAssembly and, as a finished recipe without JavaScript, on
a static page. The parameters are in [the architecture](docs/architecture.md#the-calculator-on-another-page).

On a page without Blazor, in WordPress for one, it is two lines of HTML, with [settings](docs/embed.md) for the language, the theme
and your own fertilizers:

```html
<div data-npktools></div>
<script src="https://lab.mixsystems.net/npk/embed/v1/embed.js" async></script>
```

The whole site is **5.2 MB of files, 1.7 MB in brotli**, and reaches the first recipe about 1.2 s after
the request on a warm local server. Globalization data is left out: the interface is English and every
number is parsed and formatted through the invariant culture on purpose, so the three ICU files were
2.5 MB on disk and 1.1 MB of first load buying nothing. Removing them moved no figure — the documented
tap-water anchor still reads 454 µS/cm, 2.27 meq/L and 139 ppm HCO₃⁻ in the published build.

It is published at <https://lab.mixsystems.net/npk/>. [The site](docs/site.md) says how it is built and checked, how it
gets there and what is left at the old address.

### How a setup is kept, and how it moves between browsers

Three mechanisms, and they are not alternatives — each answers a question the others cannot:

| | Answers | Reaches another browser | Survives clearing site data |
|---|---|---|---|
| **Automatic** (local storage) | don't lose my work when I close the tab | no | no |
| **The link** | carry this elsewhere, or send it to someone | yes | yes, if you kept the link |
| **The file** | keep several of these, and edit them | yes | yes |

Local storage is written on every edit, so closing the tab costs nothing. It is bound to one browser
profile on one origin — that is how browser storage works, not a shortcoming of the app. The exception
is a setup opened from a link while this browser remembers a different one: that is shown under a notice
and is not saved until you press **Keep this one**, and **Back to mine** returns to your own.

The link carries the whole setup in the fragment, so copying the address *is* the transfer. It names each
ticked salt by its permanent id, `potassium-nitrate`, so it opens with the same salts whatever joins the
catalogue later. How many salts there were comes last, so a link cut short anywhere in a chat window asks you
to check the setup instead of passing off part of it as the whole. Links written before the ids counted
positions in the catalogue of their day; that list is frozen in `LegacyCatalogue.cs`, and they still open.
Your own fertilizers travel in the link when they are ticked, with the figures of their labels. Pasting a link into an already-open tab applies it, which is the way a
shared link actually gets used.

The file is the indented JSON behind **Download file**, with every field spelled out because someone may
open it in a text editor years later. Files with the salts' old names still load. It is the one to use for a
recipe you rely on.
An unreadable file is refused with a message and leaves the setup on screen untouched.

Fertilizers of your own have a page, **My fertilizers**, and a list that "Forget" does not touch. It has a
[file](docs/fertilizer-format.md) of its own too: clearing the site data deletes the list like everything else, so download it.

Nothing leaves the device. There is no account to sync to and no request to make.

## About the solver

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

## How it works

Three components in a pipeline:

- **Mapper** turns the nutrient target and the available fertilizers into a linear program —
  variables, constraints and an objective — and turns the solver's answer back into concrete
  fertilizer weights.
- **Solver** minimises the objective (by default, cost) subject to the constraints.
- **Adapter** drives the two and is what `IFertilizerOptimizer` exposes.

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

### Nutrients covered

Nitrogen (split into nitrate, ammonium and amine), phosphorus, potassium, magnesium, sulfur, calcium,
and the trace elements iron, copper, manganese, zinc, boron, molybdenum, chlorine, silicon, selenium
and sodium. Chelated and non-chelated fractions are tracked separately: iron carries all four chelate
forms (EDTA, DTPA, EDDHA, HBED), while copper, manganese, zinc, calcium and magnesium carry EDTA only.

### Target strings

`element=value` pairs separated by spaces or commas. Element names are case-insensitive. Accepted:
`N P K Ca Mg S Fe Cu Mn Zn B Mo Cl Si Se Na`, plus `L` for water volume in liters (default `1`).
Unknown elements, malformed pairs and duplicates all raise `FormatException`. Values are always parsed
with the invariant culture, so `1.5` means one and a half regardless of regional settings.

Weights are in **grams** and ppm is `percent × grams ÷ liters × 10`.

## Migrating from NPKTools 1.x

The six `NPKTools.*` packages are replaced by this single one. Namespaces are flattened; the mechanical
part of the move is a find-and-replace:

| NPKTools 1.x | SYT.NPKTools |
| --- | --- |
| packages `NPKTools.Core`, `.Optimizer`, `.Optimizer.Preset`, `.Optimizer.PPMCalc`, `.Optimizer.PpmTargetParser` | one package, `SYT.NPKTools` |
| `NPKTools.Core.Domain.Fertilizers*` | `SYT.NPKTools.Fertilizers` |
| `NPKTools.Core.Domain.PartsPerMillion*`, `.PpmTarget*`, `NPKTools.PPMCalc`, `NPKTools.Optimizer.PpmTargetParser` | `SYT.NPKTools.Nutrients` |
| `NPKTools.Core.Domain.SolutionsFinderSettings*`, `NPKTools.Optimizer.Components`, `.Contracts` | `SYT.NPKTools.Optimization` |
| `NPKTools.Core.Domain.Collections`, `NPKTools.Optimizer.Preset` | `SYT.NPKTools` |
| `AddNpkToolsOptimizer()`, `AddNpkToolsPreset()`, `AddNpkToolsPpmCalc()`, `AddNpkToolsPpmTargetParser()` | one `AddNpkTools()` from `SYT.NPKTools.DependencyInjection`, or register the `NpkTools` factory results yourself — see [Dependency injection](#dependency-injection) |
| `AddNpkToolsOrToolsSolver()` | pass the solver: `AddNpkTools(mySolver)` or `NpkTools.CreateOptimizationService(mySolver)` |
| `Microsoft.Extensions.DependencyInjection.Abstractions` was a dependency of the library | only of the optional DI package; `SYT.NPKTools` has no dependencies |
| `IFertilizerBundleRepository.Marco()` | `.Macro()` |
| `PpmTargetBuilder.AddLitters(...)` | `.AddLiters(...)` |
| `FindSolutions` returned `(Solutions Macro, Solutions Micro)` | returns `FertilizerSolutions` |
| `Solution : List<Fertilizer>`, `Solutions : List<Solution>` | `IReadOnlyList<…>`; construct with `new Solution(fertilizers, waterLiters)` |
| `Solutions?` returns, `null` for "not found" | `Solutions`, `Solutions.Empty` |
| parameterless constructors + settable properties on the domain types | constructors only; use the builders |
| `NPKTools.Core.Common`, `NPKTools.Core.Const`/`.Constants` | internal — `ThrowIf`, `ReportFormatter`, `Labels`, `Names` are no longer public |

The full history is in [CHANGELOG.md](https://github.com/i7aket/NPKTools/blob/main/CHANGELOG.md).

## Building from source

```bash
git clone https://github.com/i7aket/NPKTools.git
cd NPKTools
dotnet build
dotnet test
```

Requires the .NET 10 SDK (pinned in `global.json`). The build treats warnings as errors, so a clean
`dotnet build` is part of the contract. NuGet versions live in `Directory.Packages.props` and shared
package metadata in `src/Directory.Build.props`; add references without a `Version` attribute.

418 tests run on Linux, Windows and macOS in CI, with coverage collected via coverlet and formatting
enforced by `dotnet format --verify-no-changes`. CodeQL scanning runs through GitHub's default setup.

## Releasing

Publishing is triggered by a version tag, not by pushes to `main`. Bump `<Version>` in
`src/Directory.Build.props`, commit it, then tag:

```bash
git tag v1.0.0-preview.5
git push origin v1.0.0-preview.5
```

The workflow refuses to publish if the tag is not valid SemVer or does not match the committed
`<Version>`, because a version pushed to NuGet.org can be unlisted but never replaced. It then builds,
runs the full test suite, and pushes to NuGet.org and GitHub Packages.

Authentication to NuGet.org uses **trusted publishing** rather than a stored API key: the job requests
an OIDC token from GitHub, NuGet.org validates it against a policy and issues a key that expires in an
hour. There is no long-lived secret in this repository to leak or rotate. The policy must match the
workflow exactly — repository owner, repository name, workflow file `release.yml`, and environment
`nuget` — so renaming this file or changing that environment breaks publishing until the policy is
updated to match.

Always release through the workflow. `dotnet pack` records the current branch in the nuspec's
`<repository>` element, so a package built locally on a feature branch carries that branch name in its
public metadata; packing from a tag ref records the tag.

## Developers

Developed by **Anatoliy Yermakov**.

- **LinkedIn**: [Anatoliy Yermakov](https://www.linkedin.com/in/anatoliyyermakov)
- **GitHub**: [i7aket](https://github.com/i7aket)

Special thanks to **Artem Frolov** for his invaluable assistance and guidance in the development of
this project.

- **LinkedIn**: [Artem Frolov](https://www.linkedin.com/in/artfrolov/)
- **GitHub**: [AqueGen](https://github.com/AqueGen)

## Contributing

See [CONTRIBUTING.md](https://github.com/i7aket/NPKTools/blob/main/CONTRIBUTING.md).

## License

Licensed under the [MIT License](https://github.com/i7aket/NPKTools/blob/main/LICENSE).
