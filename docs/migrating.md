# Migrating from NPKTools 1.x

One package, `SYT.NPKTools`, replaces the five `NPKTools.*` ones. It needs .NET 10, where they ran on .NET 8, and has no
dependencies: OR-Tools and its native files are gone. Take the old packages out, or every type is there twice:

```bash
dotnet remove package NPKTools.Optimizer     # and any other NPKTools.* there is
dotnet add package SYT.NPKTools --version 1.0.0-rc.1
```

`NPKTools.Optimizer` 1.x can crash the application, or give zeros for weights without an error, when garbage is collected while
it reads a result from OR-Tools. `SYT.NPKTools` cannot: its solver is C# all the way.

## Packages and namespaces

| NPKTools 1.x | SYT.NPKTools |
| --- | --- |
| package `NPKTools.Core` | the types are under the namespaces below |
| packages `NPKTools.Optimizer`, `NPKTools.Optimizer.Preset` | `NpkTools.CreateOptimizationService()`, `NpkTools.CreateOptimizer()` |
| package `NPKTools.Optimizer.PPMCalc` | `NpkTools.CreatePpmCalculator()` |
| package `NPKTools.Optimizer.PpmTargetParser` | `NpkTools.CreateTargetParser()` |
| `NPKTools.Core.Domain.Fertilizers` and below | `SYT.NPKTools.Fertilizers` |
| `NPKTools.Core.Domain.PartsPerMillion`, `NPKTools.Core.Domain.PpmTarget` and below, `NPKTools.PPMCalc`, `NPKTools.Optimizer.PpmTargetParser` | `SYT.NPKTools.Nutrients` |
| `NPKTools.Core.Domain.SolutionsFinderSettings` and below, `NPKTools.Optimizer.Components`, `NPKTools.Optimizer.Contracts` | `SYT.NPKTools.Optimization` |
| `NPKTools.Core.Domain.Collections`, `NPKTools.Optimizer.Preset` | `SYT.NPKTools` |

## Types and members

| NPKTools 1.x | SYT.NPKTools |
| --- | --- |
| `new GoogleOrToolsOptimizationSolver()` | nothing: the solver is part of the library. For OR-Tools implement `IOptimizationProblemSolver` and pass it to `NpkTools.CreateOptimizationService(solver)`; the repository has [an example](https://github.com/i7aket/NPKTools/tree/main/tests/SYT.NPKTools.OrToolsOracle) |
| `new FertilizerOptimizationAdapter(solver, mapper)`, `new OptimizationProblemMapper()` | `NpkTools.CreateOptimizer(solver)` |
| `new FertilizerBundleRepository()` | `NpkTools.CreateBundleRepository()` |
| `new PpmCalculationService()`, `new PpmTargetParser()` | `NpkTools.CreatePpmCalculator()`, `NpkTools.CreateTargetParser()` |
| the five registrations of these in a container | `AddNpkTools()` from `SYT.NPKTools.DependencyInjection`, or [the factory results](guide.md#dependency-injection) |
| `FertilizerCollectionBuilder.K()`, `.Mgs()`, `.Calc()` | `.PotassiumNitrate()`, `.MagnesiumSulfate()`, `.CalciumChloride()` |
| `FertilizerCollectionBuilder.CalciumNitrate()` | `.CalciumNitrateTetrahydrate()`, the pure salt. **A bag is almost always `.CalciumNitrateGreenhouse()`**, with nearly a third more nitrogen |
| `IFertilizerBundleRepository.Marco()` | `.Macro()` |
| `PpmTargetBuilder.AddLitters()` | `.AddLiters()` |
| `PpmBuilder.AddAmine()`, `FertilizerNitrogen.Amine`, `NitrogenPpm.Amine` | `.AddAmide()`, `.Amide`: the nitrogen of urea is an amide |
| `new Fertilizer(…)`, `new Ppm(…)`, `new PpmTarget(…)`, `new SolutionFinderSettings(…)`, and without arguments | `FertilizerBuilder`, `PpmBuilder`, `PpmTargetBuilder`, `SolutionFinderSettingsBuilder`. What they build cannot be changed |
| `Solution : List<Fertilizer>`, `Solutions : List<Solution>` | `IReadOnlyList<…>`; `new Solution(fertilizers, waterLiters)` |
| `IList<…>` as a parameter or a result | `IReadOnlyList<…>` |
| `(Solutions Macro, Solutions Micro)` from `FindSolutions` | `FertilizerSolutions`, with the same two names |
| classes derived from a type of the library | not possible any more |
| `NPKTools.Core.Common.ThrowIf`, `.ReportFormatter`, everything in `NPKTools.Core.Const` | not public |

## The same call, another answer

These compile as before, or nearly, and give something else.

| NPKTools 1.x | SYT.NPKTools |
| --- | --- |
| `Find…` returned null for "not found" | an empty `Solutions`. `NothingToAdd` says when that is because the target needs no salts |
| `Optimize` returned null for that as well | an empty `Solution` when nothing is needed, null when no mix reaches the target |
| `FindMacroSolutions` searched a second time without the sulfur target, and mixed those recipes in | every recipe meets the sulfur target. Leave sulfur out of the target to have it open |
| a fertilizer without a price had a price of 1 | `Price` is null. The mix is the cheapest if every salt has a price, and the lightest otherwise |

For a new application start with [`RecipeFinder`](api-reference.md#the-closest-recipe) instead: it takes macro and micro together, keeps to
safety limits and gives the closest recipe when there is no exact one.

The full history is in [CHANGELOG.md](https://github.com/i7aket/NPKTools/blob/main/CHANGELOG.md).
