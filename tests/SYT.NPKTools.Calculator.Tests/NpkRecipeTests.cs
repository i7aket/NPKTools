using System.Globalization;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Nutrients;
using SYT.NPKTools.Recipes;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers a recipe on its own, on a page that has worked it out itself or got it from the calculator.
/// </summary>
/// <remarks>The fake browser is strict: a call to JavaScript fails the test.</remarks>
public sealed class NpkRecipeTests : BunitContext
{
    private const string Hard = "&wm=ConductivityWithTests&wp=CalciumBicarbonateHard&we=0.8&wg=12.5&wk=9.5&aw=7.6&ap=5.8";

    public NpkRecipeTests() => SetRendererInfo(new RendererInfo("Server", true));

    /// <summary>What a page gets from the calculator for a setup, and what the calculator itself shows for it.</summary>
    private (Recipe Recipe, IRenderedComponent<NpkCalculator> Page) FromTheCalculator(string setup = "")
    {
        Recipe? told = null;
        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p
            .Add(c => c.Language, "en")
            .Add(c => c.InitialState, CalculatorState.FromFragment("v=3&t=" + Uri.EscapeDataString(TargetPreset.Starter.Elements + " L=100") + setup).State)
            .Add(c => c.RecipeChanged, recipe => told = recipe));
        return (told!, page);
    }

    private IRenderedComponent<NpkRecipe> Show(Recipe? recipe, string? language = "en") =>
        Render<NpkRecipe>(p => p.Add(c => c.Recipe, recipe).Add(c => c.Language, language));

    /// <summary>
    /// The page is given a recipe and nothing about the water, and still shows the figures the calculator does. Without
    /// the bicarbonate of hard water the EC would come out lower, and two figures for one tank are one too many.
    /// </summary>
    /// <param name="setup">The water and the acid.</param>
    [Theory]
    [InlineData("")]
    [InlineData(Hard)]
    [InlineData(Hard + "&ae=1&ay=Nitric60")]
    [InlineData(Hard + "&ae=1&ay=Phosphoric85")]
    [InlineData(Hard + "&ae=1&ay=Sulfuric37")]
    [InlineData("&wm=Analysis&w=Ca:60,Mg:12,Na:20,Cl:30,B:0.1")]
    [Trait("Category", "Unit")]
    public void OnItsOwn_ShowsWhatTheCalculatorShows(string setup)
    {
        (Recipe recipe, IRenderedComponent<NpkCalculator> page) = FromTheCalculator(setup);

        IRenderedComponent<NpkRecipe> alone = Show(recipe);

        foreach (string part in new[] { "h2", ".npk-recipe-tables", ".npk-facts", ".npk-stock", ".npk-metrics" })
        {
            alone.Find(".npk-recipe " + part).InnerHtml.Should().Be(page.Find(".npk-recipe " + part).InnerHtml, part);
        }
    }

    /// <summary>
    /// A recipe is for one water, and on its own there is nothing beside it to say which. What the acid brought is part
    /// of that water.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void OnItsOwn_SaysWhichWaterItIsFor()
    {
        Show(FromTheCalculator().Recipe).Markup.Should().Contain("pure water").And.NotContain("already holds");

        Show(FromTheCalculator("&wm=Analysis&w=Ca:60,Mg:12,B:0.1").Recipe).Markup.Should()
            .Contain("already holds Ca 60, Mg 12, B 0.1 ppm").And.NotContain("pure water");

        Show(FromTheCalculator(Hard + "&ae=1&ay=Nitric60").Recipe).Markup.Should().MatchRegex(@"already holds N \d");
    }

    /// <summary>
    /// With no recipe there is nothing, so that a page can pass on whatever <see cref="NpkCalculator.RecipeChanged"/>
    /// gives, and the weights for the previous target go away.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void WithNoRecipe_ThereIsNothing()
    {
        IRenderedComponent<NpkRecipe> page = Show(FromTheCalculator().Recipe);
        page.FindAll(".npk-recipe").Should().HaveCount(1);

        page.Render(p => p.Add(c => c.Recipe, null));

        page.Markup.Trim().Should().BeEmpty();
    }

    /// <summary>
    /// The language asked for, or else the page's, and it can be changed later. Numbers keep their dot in all of them.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Language_IsTheOneAskedForOrThePages()
    {
        Recipe recipe = FromTheCalculator().Recipe;
        (CultureInfo culture, CultureInfo ui) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
            IRenderedComponent<NpkRecipe> page = Show(recipe, language: null);
            page.Find(".npk").GetAttribute("lang").Should().Be("de");
            page.Find("h2").TextContent.Should().Be("Rezept für 100 L");
            page.Find(".npk-weigh").TextContent.Should().Contain("84.2 g");

            page.Render(p => p.Add(c => c.Language, "ru"));
            page.Find("h2").TextContent.Should().Be("Рецепт на 100 L");
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, ui);
        }
    }

    /// <summary>A recipe that is off, or too much of something for plants, says so here as well.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void OnItsOwn_KeepsTheWarnings()
    {
        Recipe? told = null;
        Render<NpkCalculator>(p => p
            .Add(c => c.InitialState, CalculatorState.FromFragment(
                "v=3&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20B%3D10%20L%3D100&n=5"
                + "&s=calcium-nitrate-greenhouse.potassium-nitrate.monopotassium-phosphate.magnesium-sulfate.boric-acid").State)
            .Add(c => c.RecipeChanged, recipe => told = recipe));

        Show(told).Find(".npk-recipe").TextContent.Should().Contain("Approximate: largest miss 8.8%")
            .And.MatchRegex(@"B: 10 ppm, more than the [\d.]+ ppm advised").And.Contain("Not in this solution at all: Fe");
    }
}
