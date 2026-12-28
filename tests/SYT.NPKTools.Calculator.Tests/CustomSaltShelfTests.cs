using AwesomeAssertions;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Fertilizers;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers a grower's own salts taking part in the recipe search.
/// </summary>
public class CustomSaltShelfTests
{
    private static CustomSalt Kno3() =>
        new() { Name = "Shop KNO3", Formula = "KNO3", Tank = ConcentrateType.A };

    /// <summary>
    /// An added salt appears on the shelf, ticked, and the count goes up by one.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryAddCustomSalt_PutsItOnTheShelfTicked()
    {
        CalculatorModel model = new();
        int before = model.Catalogue.Count;

        model.TryAddCustomSalt(Kno3(), out SaltProblem? problem).Should().BeTrue(because: problem?.ToString());

        model.Catalogue.Should().HaveCount(before + 1);
        model.Selected.Should().Contain("Shop KNO3");
    }

    /// <summary>
    /// A name already taken is refused. The shelf is keyed by name, so two salts sharing one would
    /// be selected and deselected together and one would silently ride along in every recipe.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryAddCustomSalt_WithATakenName_IsRefused()
    {
        CalculatorModel model = new();
        string existing = model.Catalogue[0].Name.Value;

        model.TryAddCustomSalt(
            new CustomSalt { Name = existing, Formula = "KNO3" }, out SaltProblem? problem)
            .Should().BeFalse();

        problem!.Key.Should().Be("salt.error.duplicateName");
        problem.Values.Should().Equal(existing);
    }

    /// <summary>
    /// The same custom name twice is refused for the same reason.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryAddCustomSalt_Twice_IsRefused()
    {
        CalculatorModel model = new();
        model.TryAddCustomSalt(Kno3(), out _).Should().BeTrue();

        model.TryAddCustomSalt(Kno3(), out SaltProblem? problem).Should().BeFalse();
        problem.Should().NotBeNull();
    }

    /// <summary>
    /// A custom salt stands in for a built-in one. The macro bundle generator only forms a bundle
    /// when all six macronutrients are covered, so the honest test is substitution rather than a
    /// two-salt shelf: drop the catalogue's potassium nitrate, add the grower's own, and the
    /// recipes still come out.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_UsesACustomSaltInPlaceOfABuiltInOne()
    {
        CalculatorModel model = new();
        model.Recalculate();
        model.Recipes.Should().NotBeEmpty(because: "the untouched shelf solves the starter target");

        model.Selected.Remove("Potassium Nitrate");
        model.TryAddCustomSalt(Kno3(), out SaltProblem? problem).Should().BeTrue(because: problem?.ToString());
        model.Recalculate();

        model.Recipes.Should().NotBeEmpty(because: model.Error);
        model.Recipes.SelectMany(r => r.Mix).Select(f => f.Name.Value)
            .Should().Contain("Shop KNO3");
    }

    /// <summary>
    /// Removing one takes it off the shelf and out of the selection.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void RemoveCustomSalt_TakesItOff()
    {
        CalculatorModel model = new();
        model.TryAddCustomSalt(Kno3(), out _).Should().BeTrue();

        model.RemoveCustomSalt("Shop KNO3");

        model.CustomSalts.Should().BeEmpty();
        model.Catalogue.Should().NotContain(f => f.Name.Value == "Shop KNO3");
        model.Selected.Should().NotContain("Shop KNO3");
    }

    /// <summary>
    /// An unusable description never reaches the shelf.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryAddCustomSalt_WithAnUnreadableFormula_IsRefused()
    {
        CalculatorModel model = new();

        model.TryAddCustomSalt(
            new CustomSalt { Name = "Bad", Formula = "Zz9" }, out SaltProblem? problem).Should().BeFalse();

        problem.Should().NotBeNull();
        model.CustomSalts.Should().BeEmpty();
    }

    /// <summary>
    /// A custom micronutrient salt joins the micro group, decided by composition rather than a flag.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryAddCustomSalt_ForAMicroSalt_JoinsTheMicroGroup()
    {
        CalculatorModel model = new();

        model.TryAddCustomSalt(
            new CustomSalt { Name = "Shop zinc", Formula = "ZnSO4*7H2O", Tank = ConcentrateType.B },
            out _).Should().BeTrue();

        Fertilizer added = model.Catalogue.Single(f => f.Name.Value == "Shop zinc");
        FertilizerBundleGenerator.IsMicro(added).Should().BeTrue();
    }

    /// <summary>
    /// Two bags of the same composition under two names used to crash the page. They give a recipe, and the
    /// bag it does not use is named beside the one it does.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_WithTwoBagsOfTheSameComposition_GivesARecipe()
    {
        CalculatorModel model = new();
        model.Selected.Remove("Potassium Nitrate");
        model.TryAddCustomSalt(new CustomSalt { Name = "Bag one", Formula = "KNO3" }, out _).Should().BeTrue();
        model.TryAddCustomSalt(new CustomSalt { Name = "Bag two", Formula = "KNO3" }, out _).Should().BeTrue();

        model.Recalculate();

        RecipeView[] using1 = [.. model.Recipes.Where(r => r.Mix.Any(f => f.Name.Value == "Bag one"))];
        using1.Should().NotBeEmpty(because: model.Error);
        using1.SelectMany(r => r.Mix.Substitutes).Select(f => f.Name.Value).Distinct().Should().Equal("Bag two");
        model.Recipes.SelectMany(r => r.Mix).Select(f => f.Name.Value).Should().NotContain("Bag two");
    }

    /// <summary>
    /// A number too long to read, in a formula that came in with a link, drops that salt instead of the page.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Apply_ForAFormulaWithANumberTooLarge_DropsTheSalt()
    {
        CalculatorModel model = new();

        model.Apply(new CalculatorState
        {
            CustomSalts = [new CustomSalt { Name = "Pasted", Formula = "KNO99999999999" }],
        });

        model.CustomSalts.Should().BeEmpty();
    }
}
