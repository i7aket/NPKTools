# The calculator on your page

About five minutes, whatever the page is made of:

| Your page is | You add | Where it calculates |
|---|---|---|
| [HTML, WordPress, a shop](#html) | two lines of HTML | in the visitor's browser |
| [React, Next.js](#react) | one file | in the visitor's browser |
| [Blazor Server](#blazor-server) | a package | on your server |
| [Blazor WebAssembly](#blazor-webassembly) | a package | in the visitor's browser |
| [Blazor without interactivity](#blazor-without-interactivity) | a package | on your server, one finished recipe |

In HTML and React the calculator stands in a frame that comes from our site, so it is always the current one. The visitor first
sees a finished recipe, about 20 KB, and presses a button to load the calculator, 2.3 MB. The package is part of your own
application: nothing comes from us, and your code has the setup and the recipe as C# objects.

Every way has a complete application in [`samples/`](../samples/README.md), which CI builds, opens in Chrome and uses.

## HTML

Where the calculator should stand:

```html
<div data-npktools></div>
<script src="https://lab.mixsystems.net/npk/embed/v1/embed.js" async></script>
```

It takes the language of your page. For another language, the theme, a target of your own and the fertilizers you sell there
are [four attributes](embed.md#what-you-can-set). In WordPress the two lines go into a block
[*Custom HTML*](embed.md#in-wordpress).

Sample: [`html`](../samples/html/index.html).

## React

There is no package. Copy [`NpkCalculator.tsx`](../samples/react/NpkCalculator.tsx) into your project. It needs React 18 or newer
and nothing else:

```bash
curl -O https://raw.githubusercontent.com/i7aket/NPKTools/main/samples/react/NpkCalculator.tsx
```

```tsx
import { NpkCalculator } from './NpkCalculator';

export default function Page() {
  return <NpkCalculator lang="de" />;
}
```

| Property | Unless set | |
|---|---|---|
| `lang` | `en` | One of the eight. `de-AT` counts as `de`, and a language it does not have as `en`. |
| `theme` | `auto` | `light`, `dark`, or what the visitor's system is set to. If your page has only one of the two, say which. |
| `target` | the starter target | What the calculator opens with, in ppm, and the litres: `N=150 P=50 K=210 Ca=160 Mg=50 Fe=1.4 Mn=0.55 Zn=0.33 B=0.33 Cu=0.05 Mo=0.05 L=20`. Without the last six there is no iron in the recipe, nor any other micronutrient. |
| `catalog` | the 39 salts of the library | A [file of fertilizers](fertilizer-format.md) to offer **instead of** them, as text or as an imported JSON file. |
| `onRecipe` | | Called after every calculation with [the recipe](embed.md#the-recipe), and with **null when there is none**: take the old one off your page then. |

Another `lang` or `theme` keeps what the visitor has typed in. Another `target` or `catalog` begins anew.

In Next.js the component works on a page that is rendered on the server, as above. A page that gives it `onRecipe` needs
`'use client'` in its first line, because a function cannot be sent from the server. If your site has a
Content-Security-Policy, allow `https://lab.mixsystems.net` in `frame-src`.

Sample: [`react`](../samples/react/app/page.tsx), a Next.js application that lists what to weigh under the calculator.

## Blazor Server

For a Blazor Web App on .NET 10 with interactive server components, which is `dotnet new blazor`.

```bash
dotnet add package SYT.NPKTools.Blazor --version 1.0.0-preview.1
```

If NuGet does not find it, that version is not out yet, and [`samples/`](../samples/README.md) says how to make the package
yourself. `SYT.NPKTools`, the library, comes along with it.

In the `<head>` of `App.razor`:

```razor
<link rel="stylesheet" href="@Assets["_content/SYT.NPKTools.Blazor/npktools.css"]" />
```

On any page:

```razor
@using SYT.NPKTools.Blazor

<NpkCalculator @rendermode="RenderMode.InteractiveServer" />
```

There is no service to register. `RenderMode.InteractiveWebAssembly` and `InteractiveAuto` work too, on a page of the client
project. The parameters are the language, your fertilizers, where to keep the setup and more:
[all of them](architecture.md#the-calculator-on-another-page), with [the colours](architecture.md#how-it-looks-there).

Sample: [`Server`](../samples/Server/Pages/Home.razor).

## Blazor WebAssembly

The same package in a standalone application, `dotnet new blazorwasm`:

```bash
dotnet add package SYT.NPKTools.Blazor --version 1.0.0-preview.1
```

In the `<head>` of `wwwroot/index.html`:

```html
<link rel="stylesheet" href="_content/SYT.NPKTools.Blazor/npktools.css" />
```

On any page, without a render mode, because everything is interactive there:

```razor
@using SYT.NPKTools.Blazor

<NpkCalculator StorageKey="my-app.setup" />
```

The `StorageKey` keeps the setup in the visitor's browser. Leave it out and nothing is stored.

Sample: [`WebAssembly`](../samples/WebAssembly/Pages/Home.razor).

## Blazor without interactivity

A page that is only rendered on the server cannot react to what somebody types. It can show a recipe that your code has worked
out, without a line of JavaScript. The stylesheet is that of [Blazor Server](#blazor-server), and so is the package:

```bash
dotnet add package SYT.NPKTools.Blazor --version 1.0.0-preview.1
```

```razor
@using SYT.NPKTools
@using SYT.NPKTools.Blazor
@using SYT.NPKTools.Fertilizers
@using SYT.NPKTools.Recipes

<NpkRecipe Recipe="_recipe" />

@code {
    // Null when the salts cannot make the solution. NpkRecipe then shows nothing.
    private readonly Recipe? _recipe = RecipeFinder.Find(new RecipeRequest
    {
        Target = NpkTools.CreateTargetParser().Parse("N=150 P=50 K=210 Ca=160 Mg=50 Fe=1.4 Mn=0.55 Zn=0.33 B=0.33 Cu=0.05 Mo=0.05 L=100"),
        Fertilizers = new FertilizerCollectionBuilder()
            .CalciumNitrateGreenhouse().PotassiumNitrate().Mkp().MagnesiumSulfate().Sop().Mag()
            .IronEdta().ManganeseSulfate().ZincSulfate().CopperSulfate().BoricAcid().SodiumMolybdate()
            .Build(),
    }).Recipes.FirstOrDefault();
}
```

Sample: [`StaticSsr`](../samples/StaticSsr/Pages/Home.razor).
