# SYT.NPKTools.Blazor

A fertilizer calculator for your Blazor page. A target in ppm, the salts at hand and the source water go in; what to weigh
comes out, with how close it gets, the EC and the warnings. It works on Blazor Server and in WebAssembly, on .NET 10.
[Try it](https://lab.mixsystems.net/npk/).

This is a preview: names can still change between versions.

```bash
dotnet add package SYT.NPKTools.Blazor --version 1.0.0-preview.1
```

## The calculator

The stylesheet goes into the `<head>`, in `App.razor` or `index.html`:

```html
<link rel="stylesheet" href="_content/SYT.NPKTools.Blazor/npktools.css" />
```

and the calculator on any page:

```razor
@using SYT.NPKTools.Blazor

<NpkCalculator @rendermode="RenderMode.InteractiveServer" />
```

There is no service to register. In a standalone WebAssembly application leave `@rendermode` out: everything is interactive
there. On a page of a Blazor Web App without one, the calculator is a ready-made recipe with a note that says so.

It speaks English, German, Dutch, Spanish, Polish, Turkish, Russian and Ukrainian, and takes the language of the page unless
you give it one with `Language="de"`. It stores nothing and leaves the address alone unless you ask it to.

It offers 39 common salts. To offer the fertilizers you sell, give it
[a list of your own](https://github.com/i7aket/NPKTools/blob/main/docs/architecture.md#fertilizers-of-your-own) with `Catalog`.

Visitors can add their own bags from the label, oxides included. `NpkFertilizers` is a page to manage them on:

```razor
<NpkCalculator StorageKey="my-app.setup" />
<NpkFertilizers StorageKey="my-app.setup" />   @* on another page, with the same key *@
```

## Only a recipe

`NpkRecipe` shows a recipe your code has worked out. It needs no render mode and no JavaScript:

```razor
@using SYT.NPKTools
@using SYT.NPKTools.Blazor
@using SYT.NPKTools.Fertilizers
@using SYT.NPKTools.Recipes

<NpkRecipe Recipe="_recipe" />

@code {
    private Recipe? _recipe = RecipeFinder.Find(new RecipeRequest
    {
        Target = NpkTools.CreateTargetParser().Parse("N=150 P=50 K=210 Ca=160 Mg=50 Fe=1.4 L=100"),
        Fertilizers = new FertilizerCollectionBuilder()
            .CalciumNitrateGreenhouse().PotassiumNitrate().Mkp().MagnesiumSulfate().Sop().Mag().IronEdta().Build(),
    }).Recipes.FirstOrDefault();
}
```

## More

- [All the parameters, colours and themes](https://github.com/i7aket/NPKTools/blob/main/docs/architecture.md#the-calculator-on-another-page)
- [Complete applications](https://github.com/i7aket/NPKTools/tree/main/samples): Server, WebAssembly and a static page
- [The same calculator without Blazor](https://github.com/i7aket/NPKTools/blob/main/docs/your-page.md), in React or plain HTML
- [What the figures are worth](https://github.com/i7aket/NPKTools/blob/main/docs/faq.md). No recipe from this library has been
  mixed and measured yet: the EC is an estimate, give or take 10%.
- [Changes](https://github.com/i7aket/NPKTools/blob/main/CHANGELOG.md)
