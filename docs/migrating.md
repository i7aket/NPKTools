# Migrating from NPKTools 1.x

The six `NPKTools.*` packages are replaced by this single one. Namespaces are flattened; the mechanical
part of the move is a find-and-replace:

| NPKTools 1.x | SYT.NPKTools |
| --- | --- |
| packages `NPKTools.Core`, `.Optimizer`, `.Optimizer.Preset`, `.Optimizer.PPMCalc`, `.Optimizer.PpmTargetParser` | one package, `SYT.NPKTools` |
| `NPKTools.Core.Domain.Fertilizers*` | `SYT.NPKTools.Fertilizers` |
| `NPKTools.Core.Domain.PartsPerMillion*`, `.PpmTarget*`, `NPKTools.PPMCalc`, `NPKTools.Optimizer.PpmTargetParser` | `SYT.NPKTools.Nutrients` |
| `NPKTools.Core.Domain.SolutionsFinderSettings*`, `NPKTools.Optimizer.Components`, `.Contracts` | `SYT.NPKTools.Optimization` |
| `NPKTools.Core.Domain.Collections`, `NPKTools.Optimizer.Preset` | `SYT.NPKTools` |
| `AddNpkToolsOptimizer()`, `AddNpkToolsPreset()`, `AddNpkToolsPpmCalc()`, `AddNpkToolsPpmTargetParser()` | one `AddNpkTools()` from `SYT.NPKTools.DependencyInjection`, or register the `NpkTools` factory results yourself — see [Dependency injection](guide.md#dependency-injection) |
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
