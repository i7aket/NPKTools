using AwesomeAssertions;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Concentrates;
using SYT.NPKTools.Fertilizers;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers what the calculator tells a grower about the A/B concentrate.
/// </summary>
public class ConcentrateIntegrationTests
{
    // The start screen with every calcium source unticked but the grower's own bag, so each recipe holds it.
    private static CalculatorModel WithOwnCalciumNitrate(double? solubility)
    {
        // Macronutrients only: two of the salts for the others have no published solubility either.
        CalculatorModel model = new() { TargetText = "N=150 P=50 K=210 Ca=160 Mg=50 L=100" };
        model.Selected.ExceptWith(model.Catalogue.Where(f => f.Calcium.Value > 0).Select(f => f.Name.Value));
        model.TryAddCustomSalt(
            new CustomSalt
            {
                Name = " Shop calcium nitrate ",
                Formula = "Ca(NO3)2*4H2O",
                SolubilityGramsPerLitre = solubility,
            },
            out _).Should().BeTrue();
        return model;
    }

    /// <summary>
    /// The whole catalogue ticked, which is how the page used to open: recipe 1 puts monocalcium phosphate
    /// beside two sulfates and dipotassium phosphate, and 1 L of that sets as gypsum. It used to say nothing.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_WithEverySaltTicked_WarnsAboutGypsumInTankBOfTheFirstRecipe()
    {
        CalculatorModel model = new() { TargetText = "N=150 P=50 K=210 Ca=160 Mg=50 S=65 L=100" };
        model.Selected.UnionWith(model.BuiltInNames);
        model.Selected.Remove("Calcium Nitrate, Greenhouse Grade (15.5% N, 19% Ca)");

        model.Recalculate();

        model.ConcentrateLiters.Should().Be(1);
        ConcentrateWarning warning = model.Recipes[0].Concentrate!.Warnings
            .Should().ContainSingle(w => w.Kind == ConcentrateWarningKind.PrecipitationRisk).Subject;
        warning.Tank.Should().Be(ConcentrateType.B);
        warning.Fertilizers.Should().Contain(
            ["Calcium Monobasic Phosphate", "Potassium Sulfate (SOP)", "Magnesium Sulfate Heptahydrate (MGS)"]);
    }

    /// <summary>
    /// The solubility typed off the bag is the figure the tank is checked against.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_WithASolubilityOnTheGrowersOwnSalt_ChecksTheTankAgainstIt()
    {
        CalculatorModel model = WithOwnCalciumNitrate(solubility: 20);

        model.Recalculate();

        ConcentratePlan plan = model.Recipes[0].Concentrate!;
        plan.UnknownSolubility.Should().BeEmpty();
        plan.Warnings.Should().ContainSingle(w => w.Kind == ConcentrateWarningKind.SolubilityExceeded)
            .Which.Allowed.Should().Be(20);
    }

    /// <summary>
    /// No figure, or one that a hand-edited file made impossible, leaves the salt unchecked rather than
    /// breaking the page.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData(0d)]
    [InlineData(-5d)]
    [Trait("Category", "Unit")]
    public void Recalculate_WithoutAUsableSolubility_ReportsTheSaltAsUnchecked(double? solubility)
    {
        CalculatorModel model = WithOwnCalciumNitrate(solubility);

        model.Recalculate();

        model.Recipes[0].Concentrate!.UnknownSolubility.Should().Equal("Shop calcium nitrate");
    }

    /// <summary>
    /// The figure travels in a link, or reopening the page would quietly turn the check off again.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ToFragment_CarriesTheSolubilityOfACustomSalt()
    {
        string fragment = WithOwnCalciumNitrate(solubility: 312.5).Capture().ToFragment();

        (CalculatorState? read, _) = CalculatorState.FromFragment(fragment);

        read!.CustomSalts.Should().ContainSingle().Which.SolubilityGramsPerLitre.Should().Be(312.5);
    }

    /// <summary>
    /// A link made before the figure was carried has four parts to a salt, not five, and still opens.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void FromFragment_ForALinkWithoutASolubility_StillBringsTheSalt()
    {
        (CalculatorState? read, _) = CalculatorState.FromFragment(
            "v=2&t=K%3D200%20L%3D100&cs=" + Uri.EscapeDataString("Shop nitrate~KNO3~A~"));

        CustomSalt salt = read!.CustomSalts.Should().ContainSingle().Subject;
        salt.Formula.Should().Be("KNO3");
        salt.SolubilityGramsPerLitre.Should().BeNull();
    }

    /// <summary>
    /// Two 60 L tanks do not go into a 100 L reservoir. The recipe is still shown, without a concentrate,
    /// and the page can say why.
    /// </summary>
    [Theory]
    [InlineData(50, true)]
    [InlineData(60, false)]
    [Trait("Category", "Unit")]
    public void Recalculate_ShowsAConcentrateOnlyWhenBothTanksFit(double litres, bool fits)
    {
        CalculatorModel model = new() { ConcentrateLiters = litres };

        model.Recalculate();

        model.Recipes.Should().NotBeEmpty();
        model.ConcentrateTooLarge.Should().Be(!fits);
        (model.Recipes[0].Concentrate is not null).Should().Be(fits);
    }
}
