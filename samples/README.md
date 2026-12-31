# Samples

Five complete pages with the calculator. [The calculator on your page](../docs/your-page.md) says which one is for you.

| Sample | Run it | What it shows |
|---|---|---|
| `html` | Open `html/index.html` in a browser | The calculator on a page of plain HTML |
| `react` | `npm ci` and `npm run dev` in `samples/react`, then http://localhost:5204 | The calculator in Next.js, and its recipe on the page around it. `NpkCalculator.tsx` is the file to copy |
| `Server` | `dotnet run --project samples/Server`, http://localhost:5201 | The calculator, interactive on a page that is otherwise static |
| `WebAssembly` | `dotnet run --project samples/WebAssembly`, http://localhost:5202 | The calculator in the browser, with the setup kept there |
| `StaticSsr` | `dotnet run --project samples/StaticSsr`, http://localhost:5203 | `NpkRecipe`: a recipe worked out on the server, on a page without JavaScript |

`html` and `react` show the calculator of <https://lab.mixsystems.net/npk/> in a frame. With every change, CI builds the React one
from its lock file and uses both in Chrome with the site it has just built: `scripts/site-embed.mjs`.

The other three take `SYT.NPKTools.Blazor` from NuGet and not from `src`, so they are not in the solution. In an application of
your own, the same reference is

```bash
dotnet add package SYT.NPKTools.Blazor --version 1.0.0-preview.1
```

and `SYT.NPKTools`, which `StaticSsr` works its recipe out with, comes along. If NuGet does not find that version, it is not out
yet. Then, or to run a sample with a change of your own, make the package first:

```bash
dotnet pack --configuration Release --output nupkgs
dotnet run --project samples/Server -p:RestoreAdditionalProjectSources="$PWD/nupkgs"
```

CI does that with every change, opens each one in Chrome and types into it: `scripts/package-smoke.sh`.
