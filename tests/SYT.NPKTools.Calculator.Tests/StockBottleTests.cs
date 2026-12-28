using AwesomeAssertions;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Fertilizers;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers what is too little to weigh: which salts go into a bottle, which of them share one, and how much of each.
/// </summary>
public class StockBottleTests
{
    private const string Everything =
        "N=150 P=50 K=210 Ca=160 Mg=50 Fe=2 Cu=0.05 Mn=0.5 Zn=0.05 B=0.5 Mo=0.05";

    private static RecipeView Recipe(string target, double scaleGrams, params string[] added)
    {
        CalculatorModel model = new() { TargetText = target, ScaleGrams = scaleGrams };
        model.Selected.UnionWith(model.Catalogue.Where(salt => added.Contains(salt.CatalogueId)).Select(salt => salt.Name.Value));
        model.Recalculate();
        return model.Recipes[0];
    }

    private static IEnumerable<string> Ids(StockBottle bottle) => bottle.Salts.Select(salt => salt.CatalogueId!).Order();

    /// <summary>
    /// Iron has a bottle of its own, and the other trace elements share one: Hoagland and Arnon's split.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Bottles_KeepIronApartFromTheOtherTraceElements()
    {
        RecipeView recipe = Recipe($"{Everything} L=10", 0.1);

        recipe.Bottles.Select(bottle => string.Join(' ', Ids(bottle))).Should().BeEquivalentTo(
            "iron-edta",
            "boric-acid copper-sulfate manganese-sulfate sodium-molybdate zinc-sulfate");
    }

    /// <summary>
    /// What no source mixes with the rest is not mixed with the rest: borax is alkaline.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Bottles_GiveASaltOutsideTheClassicRecipeOneOfItsOwn()
    {
        CalculatorModel model = new() { TargetText = "Mn=0.5 B=0.5 L=10" };
        model.Selected.Remove("Boric Acid");
        model.Selected.Add("Sodium Borate Decahydrate");
        model.Recalculate();

        model.Recipes[0].Bottles.Select(bottle => string.Join(' ', Ids(bottle))).Should().BeEquivalentTo("borax", "manganese-sulfate");
    }

    /// <summary>
    /// A millilitre per litre brings exactly what the recipe asks for: the bottle is a thousand times the dose.
    /// </summary>
    /// <param name="litres">The reservoir.</param>
    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(25)]
    [Trait("Category", "Unit")]
    public void Bottles_HoldAThousandLitresWorth(double litres)
    {
        RecipeView recipe = Recipe($"{Everything} L={litres}", 0.1);

        recipe.Bottles.Should().NotBeEmpty();
        foreach (StockBottle bottle in recipe.Bottles)
        {
            bottle.Millilitres.Should().BeApproximately(litres, 1e-9);
            foreach (Fertilizer salt in bottle.Salts)
            {
                (bottle.Grams(salt) * bottle.Millilitres / 1000).Should().BeApproximately(salt.Weight.Value, 1e-9);
            }
        }

        // 0.5 ppm of manganese is 0.5 g in a thousand litres, and the sulfate is 32.5 % manganese.
        recipe.Bottles.Single(bottle => bottle.Salts.Count > 1).Salts
            .Where(salt => salt.CatalogueId == "manganese-sulfate")
            .Select(salt => recipe.Bottles.Single(bottle => bottle.Salts.Contains(salt)).Grams(salt))
            .Single().Should().BeApproximately(0.5 / 0.325, 0.01);
    }

    /// <summary>
    /// A litre bottle holds what a thousand litres take. A larger reservoir would need more than the whole bottle, and
    /// one of exactly that size gains nothing from it, so the salts are reported instead.
    /// </summary>
    /// <param name="litres">The reservoir.</param>
    /// <param name="scaleGrams">The step of the scales.</param>
    [Theory]
    [InlineData(1000, 0.1)]
    [InlineData(1001, 0.1)]
    [InlineData(2000, 0.1)]
    [InlineData(5000, 1)]
    [Trait("Category", "Unit")]
    public void AReservoirTheBottleCannotServe_GetsAWarningAndNoBottle(double litres, double scaleGrams)
    {
        RecipeView recipe = Recipe($"{Everything} L={litres}", scaleGrams);

        recipe.Bottles.Should().BeEmpty();
        recipe.TooLittleToWeigh.Select(salt => salt.CatalogueId).Should().Contain(["copper-sulfate", "sodium-molybdate"]);
    }

    /// <summary>Just under that size the bottle still holds enough for its own dose.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ADose_IsNeverMoreThanTheBottleHolds()
    {
        RecipeView recipe = Recipe($"{Everything} L=999", 0.1);

        recipe.Bottles.Should().NotBeEmpty().And.OnlyContain(bottle => bottle.Millilitres < 1000);
    }

    /// <summary>Every salt of the recipe is either weighed or in one bottle, never both and never lost.</summary>
    /// <param name="litres">The reservoir.</param>
    /// <param name="scaleGrams">The step of the scales.</param>
    [Theory]
    [InlineData(0.1, 1)]
    [InlineData(1, 0.1)]
    [InlineData(100, 0.01)]
    [InlineData(1000, 0.001)]
    [Trait("Category", "Unit")]
    public void EverySalt_IsWeighedOrBottledOnce(double litres, double scaleGrams)
    {
        RecipeView recipe = Recipe($"{Everything} L={litres}", scaleGrams);

        recipe.Weighed.Concat(recipe.Bottles.SelectMany(bottle => bottle.Salts))
            .Should().BeEquivalentTo(recipe.Mix, options => options.WithoutStrictOrdering());
    }

    /// <summary>
    /// Fine scales and a large reservoir need no bottle. The threshold is ten steps of the scales.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Bottles_AppearOnlyWhereTheScalesAreTooCoarse()
    {
        Recipe($"{Everything} L=1000", 0.001).Bottles.Should().BeEmpty();

        // 1.51 g of the chelate: fifteen steps of 0.1 g, and one and a half of 1 g.
        Recipe("Fe=2 L=100", 0.1).Bottles.Should().BeEmpty();
        Recipe("Fe=2 L=100", 1).Bottles.Should().ContainSingle();
    }

    /// <summary>
    /// A macronutrient salt will not go into a litre a thousand times over, so a cup of solution on coarse scales says
    /// it cannot be weighed rather than asking for a kilogram in a bottle.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ASaltTooHeavyForABottle_IsReportedInstead()
    {
        RecipeView recipe = Recipe("N=150 P=50 K=210 Ca=160 Mg=50 L=0.5", 0.1);

        recipe.Bottles.Should().BeEmpty();
        recipe.TooLittleToWeigh.Select(salt => salt.CatalogueId).Should().Contain("calcium-nitrate-greenhouse");
    }

    /// <summary>The bottle itself has to be weighed too, and the molybdate decides what with.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ScaleNeeded_FollowsTheSmallestPortion()
    {
        RecipeView recipe = Recipe($"{Everything} L=10", 0.1);

        // 0.05 ppm of molybdenum is 0.126 g of the salt in a litre of stock, which 0.1 g scales cannot show.
        recipe.Bottles.Min(bottle => bottle.ScaleNeeded).Should().Be(0.01);
    }
}
