using System.Net;
using System.Text.RegularExpressions;
using AwesomeAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.HtmlRendering.Infrastructure;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using NSubstitute;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Nutrients;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers what a grower reads, by rendering the whole calculator: a figure the model works out is no use until it
/// is on the page.
/// </summary>
public partial class PageTests
{
    /// <summary>Four bags: calcium and potassium nitrate, monopotassium phosphate, magnesium sulfate.</summary>
    private static readonly string[] FourBags =
        ["calcium-nitrate-greenhouse", "potassium-nitrate", "monopotassium-phosphate", "magnesium-sulfate"];

    private const string MacroOnly = "N=150 P=50 K=210 Ca=160 Mg=50 L=100";

    private const string Everything =
        "N=150 P=50 K=210 Ca=160 Mg=50 Fe=2 Cu=0.05 Mn=0.5 Zn=0.05 B=0.5 Mo=0.05";

    private sealed class Address : NavigationManager
    {
        public Address() => Initialize("https://example.org/", "https://example.org/");
    }

    /// <summary>
    /// Says that the page is interactive, which <see cref="HtmlRenderer"/> denies: it is for a page that stays as it is,
    /// where the calculator is only a recipe. See <see cref="StaticModeTests"/>.
    /// </summary>
    private sealed class InteractiveRenderer(IServiceProvider services) : StaticHtmlRenderer(services, NullLoggerFactory.Instance)
    {
        protected override RendererInfo RendererInfo { get; } = new("Server", isInteractive: true);
    }

    private static async Task<string> Render(string? target = null, string[]? shelf = null, string language = "en")
    {
        CalculatorModel model = new();
        if (target is not null)
        {
            model.TargetText = target;
        }

        if (shelf is not null)
        {
            model.Selected.Clear();
            model.Selected.UnionWith(
                model.Catalogue.Where(salt => shelf.Contains(salt.CatalogueId)).Select(salt => salt.Name.Value));
        }

        await using ServiceProvider services = new ServiceCollection()
            .AddSingleton<NavigationManager, Address>()
            .AddSingleton(Substitute.For<IJSRuntime>())
            .BuildServiceProvider();
        await using InteractiveRenderer renderer = new(services);

        ParameterView parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            [nameof(NpkCalculator.InitialState)] = model.Capture(),
            [nameof(NpkCalculator.Language)] = language,
        });

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            HtmlRootComponent page = renderer.BeginRenderingComponent(typeof(NpkCalculator), parameters);
            await page.QuiescenceTask;
            return WebUtility.HtmlDecode(page.ToHtmlString());
        });
    }

    /// <summary>The recipes alone, as text with the tags taken out.</summary>
    private static string Recipes(string html) => Spaces().Replace(
        Tags().Replace(html[html.IndexOf("<article", StringComparison.Ordinal)..html.LastIndexOf("</article>", StringComparison.Ordinal)], " "),
        " ");

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    /// <summary>A cell that says nothing at all, or a quantity of nothing.</summary>
    [GeneratedRegex(@"<td[^>]*>\s*0(\.0*)?\s*<|(?<![\d.])0(\.0*)? (g|mg|mL|g/L|ppm)\b")]
    private static partial Regex Nothing();

    /// <summary>
    /// Asking for iron puts iron in the recipe. The search used to leave every micronutrient out.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task AskingForIron_PutsIronInTheRecipe()
    {
        string recipe = Recipes(await Render("N=150 P=50 K=210 Ca=160 Mg=50 Fe=2 L=100"));

        // 2 ppm in 100 L is 0.2 g of iron, and the chelate's formula is 13.26 % iron.
        recipe.Should().Contain("EDTA Fe13%").And.Contain("1.51 g");
    }

    /// <summary>
    /// Whatever has to be weighed is never shown as nothing, down to a litre with a hundredth of a ppm of molybdenum.
    /// </summary>
    /// <param name="litres">The reservoir.</param>
    [Theory]
    [InlineData("0.5")]
    [InlineData("1")]
    [InlineData("10")]
    [InlineData("100")]
    [InlineData("1000")]
    [Trait("Category", "Unit")]
    public async Task NoAmountThatIsThere_ReadsAsZero(string litres)
    {
        string html = await Render($"{Everything} L={litres}");
        string recipes = html[html.IndexOf("<article", StringComparison.Ordinal)..html.LastIndexOf("</article>", StringComparison.Ordinal)];

        recipes.Should().Contain("Molybdate").And.NotMatchRegex(Nothing().ToString());
    }

    /// <summary>
    /// Four bags cannot meet the default target. The page gives the nearest recipe, how far off it is, and the one bag
    /// that makes it exact. The figures are the plan's, worked out by an independent solver.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task FourBags_GiveTheNearestRecipeAndNameTheFifthBag()
    {
        string recipe = Recipes(await Render(MacroOnly, FourBags));

        recipe.Should().Contain("largest miss 8.8%")
            .And.Contain("Add one bag: Potassium Sulfate (SOP). With it this target is met exactly.");
    }

    /// <summary>
    /// A ready-made target says where its figures are from, and one without a source we have read says so.
    /// </summary>
    /// <param name="id">The preset.</param>
    /// <param name="note">What the note must own up to.</param>
    /// <param name="source">The start of the link, or null when there must be none.</param>
    [Theory]
    [InlineData("Starter", "not a published formula", null)]
    [InlineData("Hoagland", "1950, page 31", "https://archive.org/details/watercultureme3450hoag")]
    [InlineData("Steiner", "We have not checked them against his paper", null)]
    [InlineData("Tomato", "Eurofins manual, page 56", "https://cdnmedia.eurofins.com/")]
    [Trait("Category", "Unit")]
    public async Task AReadyMadeTarget_SaysWhereItIsFrom(string id, string note, string? source)
    {
        string html = await Render($"{TargetPreset.All.Single(p => p.Id == id).Elements} L=100");
        string card = html[..html.IndexOf("-liters\"", StringComparison.Ordinal)];

        card.Should().MatchRegex($"<option value=\"{id}\" selected").And.Contain(note).And.NotContain("Your own");
        if (source is null)
        {
            card.Should().NotContain("<a ");
        }
        else
        {
            card.Should().Contain($"<a href=\"{source}");
        }
    }

    /// <summary>Figures of the grower's own do not pass for somebody else's formula.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task ATargetOfYourOwn_IsNotCalledReadyMade()
    {
        string html = await Render(MacroOnly);

        html.Should().MatchRegex("id=\"[^\"]*-preset\"[^>]*><option value(=\"\")?( selected)?>Your own").And.NotContain("published formula");
    }

    /// <summary>A shelf that meets the target needs no advice.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task AnExactRecipe_SaysSoAndSellsNothing()
    {
        string recipe = Recipes(await Render());

        recipe.Should().Contain("Exact").And.NotContain("Approximate").And.NotContain("Add one bag");
    }

    /// <summary>One recipe is an answer and nine are homework: the rest wait behind a button.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task OtherRecipes_WaitBehindAButton()
    {
        string html = await Render();

        html.Split("<article").Should().HaveCount(2);
        html.Should().MatchRegex("aria-expanded=\"false\"[^>]*>\\s*Show \\d+ more recipe");
    }

    /// <summary>On a phone the page is read in the order it is written, so the recipe comes before the salts.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task TheRecipe_ComesAfterTheTargetAndBeforeTheSalts()
    {
        string html = await Render();

        html.IndexOf("-t-N\"", StringComparison.Ordinal).Should().BeLessThan(html.IndexOf("<article", StringComparison.Ordinal));
        html.IndexOf("<article", StringComparison.Ordinal).Should().BeLessThan(html.IndexOf("class=\"npk-salt-list\"", StringComparison.Ordinal));
    }

    /// <summary>The nitrogen by form, and the EC with the margin it is known to.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task TheCard_ShowsTheNitrogenFormsAndTheRangeOfTheEc()
    {
        string recipe = Recipes(await Render());

        recipe.Should().MatchRegex(@"93\.\d% nitrate, 6\.\d% ammonium, 0% amide")
            .And.MatchRegex(@"EC about \d\.\d mS/cm \(\d\.\d–\d\.\d\)");
    }

    /// <summary>
    /// A target of macronutrients alone starves the plants of the rest in time, and nobody has to know that beforehand.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task MissingNutrients_AreNamed()
    {
        Recipes(await Render(MacroOnly)).Should().Contain("Not in this solution at all: Fe, Mn, Zn, Cu, B, Mo.");
        Recipes(await Render()).Should().NotContain("Not in this solution at all");
    }

    /// <summary>
    /// A target above what plants stand is met as asked, but not in silence.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task ATargetThatHarmsPlants_IsWarnedAbout()
    {
        Recipes(await Render("N=150 P=50 K=210 Ca=160 Mg=50 B=10 L=100")).Should().MatchRegex(@"B: 10 ppm, more than the [\d.]+ ppm advised");
    }

    /// <summary>What no ticked salt supplies is named beside the recipe for everything else.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task WhatNoSaltSupplies_IsNamedBesideTheRecipe()
    {
        string recipe = Recipes(await Render("N=150 P=50 K=210 Ca=160 Mg=50 Fe=2 Mo=0.05 L=100", FourBags));

        recipe.Should().Contain("None of the ticked salts supplies Fe, Mo").And.Contain("KH₂PO₄");
    }

    /// <summary>
    /// On a reservoir too large for a bottle, the warning is all that says the copper cannot be weighed on these scales.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task WhatNeitherTheScalesNorABottleCanMeasure_IsNamed()
    {
        string recipe = Recipes(await Render($"{Everything} L=2000"));

        recipe.Should().MatchRegex(@"Too little for scales with a 0\.1 g step: [^.]*Copper Sulfate")
            .And.NotContain("Stock bottles").And.NotContain(" mL </td>");
    }

    /// <summary>The bottle has to be weighed as well, and the scales that cannot do that are told apart.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task ABottleTheScalesCannotWeigh_AsksForFinerOnes()
    {
        Recipes(await Render($"{Everything} L=10")).Should().Contain("For the bottles you need scales with a step of 0.01 g or finer.");
        Recipes(await Render("N=150 P=50 K=210 Ca=160 Mg=50 Fe=2 L=10")).Should().Contain("Stock bottles")
            .And.NotContain("For the bottles you need scales");
    }

    /// <summary>
    /// The concentrate holds the whole recipe, so the salts in the bottles are in it too, and making both doses them twice.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task BottlesBesideAConcentrate_AreNotBothToBeUsed()
    {
        Recipes(await Render($"{Everything} L=10")).Should()
            .MatchRegex("leave what is in them out of the tanks, or the plants get it twice: [^.]*Boric Acid");
        Recipes(await Render("N=150 P=50 K=210 Ca=160 Mg=50 L=100")).Should().Contain("Concentrate").And.NotContain("out of the tanks");
    }

    /// <summary>
    /// Potassium chloride is held to the chloride plants stand, so on its own it cannot bring the potassium.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task WhatTheSaltsCannotReach_IsNamed()
    {
        Recipes(await Render("N=150 K=210 Ca=160 L=100", ["calcium-nitrate-greenhouse", "potassium-chloride"])).Should()
            .Contain("The ticked salts cannot bring K up to the target");
    }

    /// <summary>The recipe is read at a bench, so it can go there on paper.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task TheRecipe_CanBePrinted()
    {
        (await Render()).Should().MatchRegex(@"<button[^>]*>\s*Print\s*</button>");
    }

    /// <summary>The bags are named in the language of the page, with the formula beside them to check against.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task Salts_AreNamedInTheLanguageOfThePage()
    {
        string recipe = Recipes(await Render(MacroOnly, FourBags, "ru"));

        recipe.Should().Contain("Добавьте один мешок: Сульфат калия.").And.Contain("Калиевая селитра").And.Contain("KNO₃");
    }

    /// <summary>
    /// Every kind of answer renders in every language with nothing left unfilled: no key and no placeholder on screen.
    /// </summary>
    /// <param name="language">The language.</param>
    [Theory]
    [InlineData("en")]
    [InlineData("ru")]
    [InlineData("uk")]
    [InlineData("nl")]
    [InlineData("de")]
    [InlineData("es")]
    [InlineData("pl")]
    [InlineData("tr")]
    [Trait("Category", "Unit")]
    public async Task EveryLanguage_FillsEverySentence(string language)
    {
        string page =
            await Render($"{Everything} L=1", language: language) +
            await Render("N=150 P=50 K=210 Ca=160 Mg=50 Fe=2 B=10 L=100", FourBags, language) +
            await Render("Fe=2 L=100", FourBags, language) +
            string.Concat(await Task.WhenAll(TargetPreset.All.Select(p => Render($"{p.Elements} L=100", language: language))));

        page.Should().NotMatchRegex(@"\{\d\}").And.NotMatchRegex(@">\s*(target|recipe|recipes|stock|salt|error)\.[a-z]+[\w.-]*\s*<");
    }
}
