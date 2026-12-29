using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Blazor.Components;
using SYT.NPKTools.Blazor.Localisation;
using SYT.NPKTools.Nutrients;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers the warnings a panel has to show, by rendering it: a sentence in the resource files warns nobody
/// until the markup uses it.
/// </summary>
public class PanelTests
{
    private readonly Translations _t = new();

    private async Task<string> Render<T>(CalculatorModel model, Dictionary<string, object?>? parameters = null)
        where T : IComponent
    {
        await using ServiceProvider services = new ServiceCollection()
            .AddCascadingValue(_ => model).AddCascadingValue(_ => _t).BuildServiceProvider();
        await using HtmlRenderer renderer = new(services, NullLoggerFactory.Instance);

        return await renderer.Dispatcher.InvokeAsync(async () => WebUtility.HtmlDecode(
            (await renderer.RenderComponentAsync<T>(ParameterView.FromDictionary(parameters ?? []))).ToHtmlString()));
    }

    private static CalculatorModel WithAcid(string? id)
    {
        CalculatorModel model = new()
        {
            Mode = WaterInputMode.Conductivity,
            WaterEc = 0.471,
            AcidEnabled = true,
            AcidId = id,
        };
        model.Recalculate();
        return model;
    }

    /// <summary>
    /// With no bottle chosen the picker says so, and there is no dose to act on.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task AcidPanel_BeforeAnAcidIsChosen_AsksForOneAndShowsNoDose()
    {
        string html = await Render<AcidPanel>(WithAcid(null));

        html.Should().Contain(_t["acid.choose"]).And.Contain(_t["acid.unchosen"]);
        html.Should().NotContain(" selected").And.NotContain(_t["acid.metric.strength"]);
    }

    /// <summary>
    /// Beside every dose: how to pour it. The restriction appears for the acids it covers and only those.
    /// </summary>
    /// <param name="id">The acid.</param>
    /// <param name="limit">The EU limit to name, or null for none.</param>
    [Theory]
    [InlineData("Nitric60", "3")]
    [InlineData("Nitric38", "3")]
    [InlineData("Sulfuric98", "15")]
    [InlineData("Sulfuric37", "15")]
    [InlineData("Phosphoric85", null)]
    [InlineData("Phosphoric75", null)]
    [Trait("Category", "Unit")]
    public async Task AcidPanel_WithADose_SaysHowToPourItAndWhoMayHaveIt(string id, string? limit)
    {
        string html = await Render<AcidPanel>(WithAcid(id));

        html.Should().Contain(_t["acid.metric.strength"]).And.Contain(_t["acid.safety"]);
        if (limit is null)
        {
            html.Should().NotContain("2019/1148");
        }
        else
        {
            html.Should().Contain(_t.Format("acid.euLimit", limit));
        }
    }

    /// <summary>
    /// Empty and zero are two answers, and the field shows which one it holds.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task ElementGrid_ShowsAnOpenFieldAsAutoAndAZeroAsZero()
    {
        CalculatorModel model = new() { TargetText = "Fe=0 L=10" };

        string html = await Render<ElementGrid>(model, new()
        {
            ["Elements"] = ElementGroups.Micro,
            ["Value"] = (string element) => model.TargetFields[element],
            ["Prefix"] = "t",
            ["Placeholder"] = _t["recipe.auto"],
        });

        html.Split("placeholder=\"auto\"").Should().HaveCount(ElementGroups.Micro.Count + 1);
        html.Split("value=\"").Should().HaveCount(2);
        html.Should().MatchRegex("id=\"t-Fe\"[^>]*value=\"0\"");
    }

    /// <summary>
    /// The figure is anions minus cations. It is not how much acid went in, and used to be labelled as if it were.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task RecipeCard_NamesTheChargeBalanceForWhatItIs()
    {
        CalculatorModel model = new();
        model.Recalculate();

        string html = await Render<RecipeCard>(model, new()
        {
            ["Recipe"] = model.Recipes[0],
            ["Title"] = "Recipe",
        });

        html.Should().Contain("Charge balance").And.NotContain("Acid added");
    }
}
