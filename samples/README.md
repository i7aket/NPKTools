# Samples

Three complete applications with the calculator from NuGet. Copy one, or run it:

```bash
dotnet run --project samples/Server
```

| Sample | Address | What it shows |
|---|---|---|
| `Server` | http://localhost:5201 | The calculator, interactive on a page that is otherwise static |
| `WebAssembly` | http://localhost:5202 | The calculator in the browser, with the setup kept there |
| `StaticSsr` | http://localhost:5203 | `NpkRecipe`: a recipe worked out on the server, on a page without JavaScript |

They take `SYT.NPKTools.Blazor` from NuGet and not from `src`, so they are not in the solution, and to run one before the
first version is published, or with a change of your own, there has to be a package:

```bash
dotnet pack --configuration Release --output nupkgs
dotnet run --project samples/Server -p:RestoreAdditionalProjectSources="$PWD/nupkgs"
```

CI does that with every change, opens each one in Chrome and types into it: `scripts/package-smoke.sh`.
