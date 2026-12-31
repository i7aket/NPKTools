# SYT.NPKTools

<img src="https://raw.githubusercontent.com/i7aket/NPKTools/main/assets/logo.png" alt="NPKTools logo" width="200"/>

[![CI](https://github.com/i7aket/NPKTools/actions/workflows/ci.yml/badge.svg)](https://github.com/i7aket/NPKTools/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/SYT.NPKTools.svg)](https://www.nuget.org/packages/SYT.NPKTools/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/i7aket/NPKTools/blob/main/LICENSE)

Say what you want in the tank, in ppm, and which bags of fertilizer you have. NPKTools works out how much of each to weigh.

- **Growing something?** Use [the calculator](https://lab.mixsystems.net/npk/), in eight languages and with nothing to install.
- **Have a website?** [Put the calculator on it](https://github.com/i7aket/NPKTools/blob/main/docs/your-page.md): HTML, WordPress, React or Blazor.
- **Writing .NET?** Take the library. It has no dependencies and nothing native, so it runs on a server and in the browser.

```bash
dotnet add package SYT.NPKTools --version 1.0.0-rc.1
```

> **This is `1.0.0-rc.1`**, for .NET 10: what is public in it is what 1.0.0 will have, unless somebody finds a mistake.
> [What changed since preview.5](https://github.com/i7aket/NPKTools/blob/main/CHANGELOG.md). It supersedes the `NPKTools.*` packages,
> which are no longer updated: see [Migrating from NPKTools 1.x](#migrating-from-npktools-1x).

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

That is the shelf and the target the [calculator](https://lab.mixsystems.net/npk/) opens with. Three things to know:

- **Sulfur is not in the target on purpose.** What you leave out is "auto": it comes along with the magnesium and the
  potassium, here 104 ppm, and `recipe.Elements` shows it. `S=0` keeps out all five sulfates on this shelf, and with
  them manganese, zinc and copper, which nothing else here brings. The recipe is then `Approximate` with no warnings,
  and `result.Unsupplied` names the three.
- **When the salts cannot reach the target**, you get the closest mix, marked `Approximate`, and how far off each element
  is. Read `recipe.Warnings` either way: they name toxic amounts of a micronutrient. Ammonium, urea and chloride are kept
  within [limits](https://github.com/i7aket/NPKTools/blob/main/docs/api-reference.md#safety-limits) for you.
- **There are two calcium nitrates.** `CalciumNitrateGreenhouse()` is the bag growers buy, with 15.5% N and 19% Ca. The pure
  tetrahydrate has 11.9% N, and weighing the bag out by a recipe for that one overdoses nitrogen by nearly a third.
  [Which one do I have?](https://github.com/i7aket/NPKTools/blob/main/docs/faq.md#which-calcium-nitrate-do-i-have)

No figures of your own yet? `TargetPreset` has four [ready-made targets](https://github.com/i7aket/NPKTools/blob/main/docs/faq.md#where-do-the-ready-made-targets-come-from),
and says which of them have a source: `NpkTools.CreateTargetParser().Parse($"{TargetPreset.Tomato.Elements} L=100")`.

## What else it does

| | |
| --- | --- |
| [Source water](https://github.com/i7aket/NPKTools/blob/main/docs/guide.md#account-for-your-source-water) | What tap or well water brings comes off the target. Ignored, it means 45% too much calcium in the example there. |
| [Acid](https://github.com/i7aket/NPKTools/blob/main/docs/examples.md#how-much-acid-a-water-needs) | The dose that brings water to a pH, and the nutrient that comes with it. |
| [EC](https://github.com/i7aket/NPKTools/blob/main/docs/guide.md#predict-what-the-ec-meter-will-say) | What the meter should read, give or take 10%. |
| [mM, meq/L and ratios](https://github.com/i7aket/NPKTools/blob/main/docs/guide.md#mm-and-meql-and-what-the-charge-balance-tells-you) | The figures of the published formulas, and which way the mix moves the pH. |
| [Concentrates](https://github.com/i7aket/NPKTools/blob/main/docs/guide.md#mix-once-a-month-not-every-watering) | Tanks A and B, with a warning about what would precipitate or not dissolve. |
| [Labels and files](https://github.com/i7aket/NPKTools/blob/main/docs/fertilizer-format.md) | A bag as it is printed, P₂O₅ and K₂O included, and lists of them in a file. |
| [Formulas](https://github.com/i7aket/NPKTools/blob/main/docs/examples.md#a-salt-from-its-chemical-formula) | A salt from `Ca(NO3)2*4H2O`. |

The figures from the physical world have their sources beside them, and where there is none, that is said. No recipe from
this library has been mixed and measured yet, so make a small batch first.

## Packages

| Package | Take it for |
| --- | --- |
| [`SYT.NPKTools`](https://www.nuget.org/packages/SYT.NPKTools/) | The library. No dependencies. |
| [`SYT.NPKTools.DependencyInjection`](https://www.nuget.org/packages/SYT.NPKTools.DependencyInjection/) | `services.AddNpkTools()` in one line. [Without it](https://github.com/i7aket/NPKTools/blob/main/docs/guide.md#dependency-injection) it is three. |
| [`SYT.NPKTools.Blazor`](https://www.nuget.org/packages/SYT.NPKTools.Blazor/) | The calculator as a component. It has a version of its own and stays a preview for longer. |

## Documentation

- [The calculator on your page](https://github.com/i7aket/NPKTools/blob/main/docs/your-page.md): Blazor Server, WebAssembly, static pages, React, HTML
- [The guide](https://github.com/i7aket/NPKTools/blob/main/docs/guide.md): most of the table above at length, with the reasoning
- [Worked examples](https://github.com/i7aket/NPKTools/blob/main/docs/examples.md), every one of them a test
- [API reference](https://github.com/i7aket/NPKTools/blob/main/docs/api-reference.md)
- [Questions the numbers raise](https://github.com/i7aket/NPKTools/blob/main/docs/faq.md)
- [Architecture](https://github.com/i7aket/NPKTools/blob/main/docs/architecture.md), the solver included, and [the site](https://github.com/i7aket/NPKTools/blob/main/docs/site.md)
- [Changes](https://github.com/i7aket/NPKTools/blob/main/CHANGELOG.md) and [contributing](https://github.com/i7aket/NPKTools/blob/main/CONTRIBUTING.md)

## Migrating from NPKTools 1.x

One package replaces the five, and most of the move is a find-and-replace. [The table](https://github.com/i7aket/NPKTools/blob/main/docs/migrating.md) has every name.

## Developers

Developed by **Anatoliy Yermakov**.

- **LinkedIn**: [Anatoliy Yermakov](https://www.linkedin.com/in/anatoliyyermakov)
- **GitHub**: [i7aket](https://github.com/i7aket)

Special thanks to **Artem Frolov** for his invaluable assistance and guidance in the development of
this project.

- **LinkedIn**: [Artem Frolov](https://www.linkedin.com/in/artfrolov/)
- **GitHub**: [AqueGen](https://github.com/AqueGen)

## License

Licensed under the [MIT License](https://github.com/i7aket/NPKTools/blob/main/LICENSE).
