using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Blazor.Localisation;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers the calculator where nothing on it can work: on a page without a render mode, for good, and on any other
/// page until the connection or the runtime is there.
/// </summary>
/// <remarks>The fake browser is strict, so these tests also say that neither needs a line of JavaScript.</remarks>
public sealed class StaticModeTests : BunitContext
{
    private const string HardWaterAndAcid =
        "v=3&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20L%3D100&n=4"
        + "&s=calcium-nitrate-greenhouse.potassium-nitrate.monopotassium-phosphate.magnesium-sulfate"
        + "&wm=ConductivityWithTests&wp=CalciumBicarbonateHard&we=0.8&wg=12.5&wk=9.5&aw=7.6&ap=5.8&ae=1&ay=Nitric60";

    private static readonly Translations T = new();

    private IRenderedComponent<NpkCalculator> Page(bool interactive, IComponentRenderMode? mode, string? setup = null)
    {
        SetRendererInfo(new RendererInfo(interactive ? "Server" : "Static", interactive));
        return Render<NpkCalculator>(p =>
        {
            p.Add(c => c.Language, "en").Add(c => c.InitialState, CalculatorState.FromFragment(setup).State);
            if (mode is not null)
            {
                p.SetAssignedRenderMode(mode);
            }
        });
    }

    /// <summary>
    /// Without a render mode the calculator is a recipe and a word on how to get the rest. It used to be a page of
    /// fields that take what is typed and do nothing with it, under a recipe for something else.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void WithoutARenderMode_ThereIsARecipeAndAHintAndNothingToTypeInto()
    {
        IRenderedComponent<NpkCalculator> page = Page(interactive: false, mode: null);

        page.FindAll("input, select, button").Should().BeEmpty();
        page.Find(".npk-notice").TextContent.Should().Contain("@rendermode").And.Contain("<NpkCalculator>");
        string weights = page.Find(".npk-weigh").InnerHtml;

        weights.Should().Be(Page(interactive: true, RenderMode.InteractiveServer).Find(".npk-weigh").InnerHtml);
    }

    /// <summary>
    /// The water is not on the page then, so the recipe says which water it is for. For another it is a wrong one.
    /// </summary>
    /// <param name="setup">The setup, or null for the starter example in osmosis water.</param>
    /// <param name="says">What it must say.</param>
    [Theory]
    [InlineData(null, "pure water")]
    [InlineData(HardWaterAndAcid, "water that already holds N ")]
    [Trait("Category", "Unit")]
    public void WithoutARenderMode_TheRecipeSaysWhichWaterItIsFor(string? setup, string says)
    {
        Page(interactive: false, mode: null, setup).Find(".npk-recipe").TextContent.Should().Contain(says);
        Page(interactive: true, RenderMode.InteractiveServer, setup).Find(".npk-recipe").TextContent.Should()
            .NotContain(says, because: "the water is on the page");
    }

    /// <summary>
    /// The acid is part of the recipe: whoever leaves it out is short of its nitrogen. So the dose stays, with how to
    /// pour it, in fields nobody can change.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void WithoutARenderMode_TheDoseOfAcidIsStillThere()
    {
        IRenderedComponent<NpkCalculator> page = Page(interactive: false, mode: null, HardWaterAndAcid);

        page.Markup.Should().Contain(T["acid.metric.volume"]).And.Contain(T["acid.safety"]);
        page.FindAll("input, select").Select(IsOff).Should().NotBeEmpty().And.OnlyContain(off => off);
    }

    /// <summary>
    /// Until it is interactive the calculator shows everything it will have, switched off: what is typed before that is
    /// lost. The hint is for a page that stays like this.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void WhilePrerendered_TheFieldsAreThereAndSwitchedOff()
    {
        IRenderedComponent<NpkCalculator> page = Page(interactive: false, RenderMode.InteractiveServer);

        page.FindAll("input, select, button").Select(IsOff).Should().HaveCountGreaterThan(40).And.OnlyContain(off => off);
        page.FindAll(".npk-recipe").Should().HaveCount(1);
        page.Markup.Should().NotContain("@rendermode");

        Page(interactive: true, RenderMode.InteractiveServer).FindAll("input, select, button").Select(IsOff)
            .Should().HaveCountGreaterThan(40).And.OnlyContain(off => !off);
    }

    private static bool IsOff(IElement field) => field.Closest("fieldset[disabled]") is not null;
}
