using System.Text.Json;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Catalog;
using SYT.NPKTools.Concentrates;
using SYT.NPKTools.Recipes;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers a calculator that offers the fertilizers of the site it is on, through <see cref="NpkCalculator.Catalog"/>.
/// </summary>
public class SiteCatalogTests : BunitContext
{
    public SiteCatalogTests() => SetRendererInfo(new RendererInfo("Server", true));

    /// <summary>A two-part feed as a shop would describe it, which meets a target of N, P, K, Ca and Mg.</summary>
    private static readonly FertilizerDefinition[] Shop =
    [
        Salt("shop-feed", "Крона 4-18-38", ("N-NO3", 4), ("P", 7.86), ("K", 31.55), ("Fe", 0.4)) with { SolubilityGPerL = 250 },
        Salt("shop-calcium", "Крона Calcium", ("N-NO3", 14.4), ("N-NH4", 1.1), ("Ca", 19)) with { SolubilityGPerL = 10 },
        Salt("shop-magnesium", "Крона Magnesium", ("Mg", 9.8), ("S", 13)),
        Salt("shop-green", "Крона Green", ("N-urea", 46)),
        Salt("shop-chloride", "Крона Chloride", ("K", 52), ("Cl", 47)),
    ];

    private static FertilizerDefinition Salt(string id, string name, params (string Nutrient, double Percent)[] label) => new()
    {
        Id = id,
        Name = name,
        Label = [.. label.Select(line => new LabelLine(line.Nutrient, LabelBasis.Element, line.Percent))],
    };

    private static string[] Offered(IRenderedComponent<NpkCalculator> page) =>
        [.. page.FindAll(".npk-salt-row > span:not(.npk-formula)").Select(row => row.TextContent)];

    /// <summary>
    /// The shop's fertilizers are what is on offer and what the recipe is made of, and nothing of the library's is.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Catalog_TakesThePlaceOfTheLibrarysSalts()
    {
        Recipe? recipe = null;

        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p
            .Add(c => c.Language, "de")
            .Add(c => c.Catalog, Shop)
            .Add(c => c.RecipeChanged, (Recipe? found) => recipe = found));

        Offered(page).Should().BeEquivalentTo(Shop.Select(salt => salt.Name));
        recipe!.Mix.Select(salt => salt.CatalogueId).Should().BeSubsetOf(["shop-feed", "shop-calcium", "shop-magnesium"])
            .And.Contain("shop-calcium");
        page.Find("article").TextContent.Should().Contain("Крона Calcium");
    }

    /// <summary>
    /// Without a catalogue, or with the library's own, it is the same calculator to the last ppm.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Catalog_WithTheBuiltInSalts_ChangesNothing()
    {
        static object Screen(CalculatorModel model)
        {
            model.Recalculate();
            return new
            {
                model.BuiltInNames,
                Selected = model.Selected.Order().ToArray(),
                Recipes = model.Recipes.Select(recipe => new
                {
                    Grams = recipe.Mix.Select(salt => (salt.CatalogueId, Math.Round(salt.Weight.Value, 6))).ToArray(),
                    Warnings = recipe.Concentrate!.Warnings.Select(warning => (warning.Kind, warning.Message)).ToArray(),
                }).ToArray(),
            };
        }

        Screen(new CalculatorModel(FertilizerCatalog.BuiltIn)).Should().BeEquivalentTo(Screen(new CalculatorModel()));
    }

    /// <summary>
    /// Both together. The library's salts are ticked as in any calculator, the shop's are there to be used, and urea and
    /// chloride wait until somebody asks for them.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Selected_WithBothCatalogues_IsTheUsualSaltsAndTheShopsOwn()
    {
        CalculatorModel both = new([.. FertilizerCatalog.BuiltIn, .. Shop]);

        both.BuiltInNames.Should().HaveCount(39 + Shop.Length);
        both.Selected.Should().BeEquivalentTo([.. new CalculatorModel().Selected, .. Shop.Take(3).Select(salt => salt.Name)]);
    }

    /// <summary>What is worth buying comes from the shop, and is never its urea or its chloride.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Advice_IsForSomethingOnOffer()
    {
        CalculatorModel model = new(Shop) { TargetText = "N=150 P=30 K=120 Ca=160 Mg=30 L=100" };
        model.Selected.Remove("Крона Calcium");

        model.Recalculate();

        model.Advice!.Salt.CatalogueId.Should().Be("shop-calcium");

        CalculatorModel urea = new([Shop[2], Shop[3]]) { TargetText = "N=100 Mg=30 L=100" };
        urea.Recalculate();
        urea.UncoveredElements.Should().Equal("N");
        urea.Advice.Should().BeNull();
    }

    /// <summary>
    /// A salt of the library under the shop's own name goes by that name, in every language. Under the library's name it
    /// is translated as before.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ASaltOfTheLibrary_UnderTheShopsName_KeepsIt()
    {
        FertilizerDefinition nitrate = FertilizerCatalog.BuiltIn.Single(salt => salt.Id == "potassium-nitrate");
        FertilizerDefinition boric = FertilizerCatalog.BuiltIn.Single(salt => salt.Id == "boric-acid");

        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p
            .Add(c => c.Language, "de")
            .Add(c => c.Catalog, [nitrate with { Name = "Krone K 46" }, boric]));

        Offered(page).Should().Equal("Krone K 46", "Borsäure");
    }

    /// <summary>
    /// The concentrate is checked against the shop's figures. One it does not give is reported as unknown, though the
    /// library has a figure for a salt of that name: the shop's may be anything. A salt of the library keeps the published
    /// one whatever it is called.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Concentrate_IsCheckedAgainstTheShopsSolubilities()
    {
        FertilizerDefinition sulfate = FertilizerCatalog.BuiltIn.Single(salt => salt.Id == "potassium-sulfate");
        CalculatorModel model = new(
        [
            Shop[0], Shop[1],
            Shop[2] with { Name = "Magnesium Sulfate Heptahydrate (MGS)" },
            sulfate with { Name = "Krone SOP", SolubilityGPerL = null },
        ])
        {
            TargetText = "N=150 P=30 K=250 Ca=160 Mg=30 L=100",
        };

        model.Recalculate();

        ConcentratePlan plan = model.Recipes[0].Concentrate!;
        plan.Warnings.Where(w => w.Kind == ConcentrateWarningKind.SolubilityExceeded).SelectMany(w => w.Fertilizers)
            .Should().Contain("Крона Calcium", because: "10 g/L is not much");
        plan.UnknownSolubility.Should().Equal("Magnesium Sulfate Heptahydrate (MGS)");
        model.Recipes[0].Mix.Select(salt => salt.Name.Value).Should().Contain("Krone SOP");
    }

    /// <summary>
    /// A link carries the shop's ids. The same page opens it whole, whatever the names are by then, and a page without
    /// these salts says that some are missing. Links to the library's salts open where it is on offer.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ALink_CarriesTheShopsSalts()
    {
        CalculatorModel sender = new(Shop);
        sender.Selected.Remove("Крона 4-18-38");
        string link = sender.Capture().ToFragment();

        CalculatorModel same = new([.. Shop.Select(salt => salt with { Name = $"New {salt.Name}" })]);
        same.Open(link, saved: null).Should().BeTrue();
        same.Selected.Should().BeEquivalentTo("New Крона Calcium", "New Крона Magnesium");

        new CalculatorModel().Open(link, saved: null).Should().BeFalse();

        string old = new CalculatorModel().Capture().ToFragment();
        CalculatorModel both = new([.. FertilizerCatalog.BuiltIn, .. Shop]);
        both.Open(old, saved: null).Should().BeTrue();
        both.Selected.Should().BeEquivalentTo(new CalculatorModel().Selected);
        new CalculatorModel(Shop).Open(old, saved: null).Should().BeFalse();
    }

    /// <summary>A salt the grower typed in under a name the shop has too stays a salt of its own.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ASaltOfTheGrowers_WithANameTheShopHas_IsKeptBesideIt()
    {
        CalculatorModel grower = new();
        grower.TryAddCustomSalt(new CustomSalt { Name = "Крона Calcium", Formula = "CaCl2" }, out _).Should().BeTrue();

        CalculatorModel page = new(Shop);
        page.Apply(grower.Capture());

        page.CustomSalts.Should().ContainSingle().Which.Name.Should().Be("Крона Calcium (2)");
        page.Selected.Should().BeEquivalentTo("Крона Calcium (2)");
        page.TryAddCustomSalt(new CustomSalt { Name = "shop-feed", Formula = "KNO3" }, out _).Should().BeFalse();
    }

    /// <summary>
    /// A list with a mistake in it stops the page at once, with the name and the reason. Left to run it would offer a
    /// fertilizer that is not what the bag says.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Catalog_WithAnError_IsRefused()
    {
        Action render = () => Render<NpkCalculator>(p => p.Add(c => c.Catalog, [.. Shop, Salt("bad", "Bad", ("Ca", 190))]));

        render.Should().Throw<ArgumentException>().WithMessage("*Bad*number 6*Ca*0 to 100*");
    }

    /// <summary>Two calculators on one page have each their own list.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TwoCalculators_HaveAListEach()
    {
        IRenderedComponent<NpkCalculator> shop = Render<NpkCalculator>(p => p.Add(c => c.Catalog, Shop));
        IRenderedComponent<NpkCalculator> plain = Render<NpkCalculator>();

        Offered(shop).Should().HaveCount(Shop.Length);
        Offered(plain).Should().HaveCount(39);
    }

    /// <summary>
    /// A static page hands an interactive calculator its parameters as JSON, each by the type of the object itself. The
    /// list a collection expression makes for an interface has a type nothing can be read into, so the page needs an array.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Catalog_SurvivesTheWayFromAStaticPage()
    {
        static CalculatorModel Arrive(IReadOnlyList<FertilizerDefinition> list) => new((IReadOnlyList<FertilizerDefinition>?)
            JsonSerializer.Deserialize(JsonSerializer.Serialize(list, list.GetType(), JsonSerializerOptions.Web), list.GetType(), JsonSerializerOptions.Web));

        Arrive(Shop).BuiltInNames.Should().Equal(new CalculatorModel(Shop).BuiltInNames);
        Arrive(FertilizerCatalog.BuiltIn).BuiltInNames.Should().Equal(new CalculatorModel().BuiltInNames);
        Arrive(FertilizerCatalog.Read(FertilizerCatalog.Write(Shop)).Items).BuiltInNames.Should().HaveCount(Shop.Length);
    }
}
