using AwesomeAssertions;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers what somebody finds before they have chosen anything.
/// </summary>
/// <remarks>
/// The search minimises weight, so whatever is ticked by default decides what a first recipe is made of.
/// With the whole catalogue ticked that was urea and potassium chloride, which nobody had asked for.
/// </remarks>
public class StartScreenTests
{
    // Written by the version before this one on a first visit, with nothing touched.
    private const string OldStartScreen =
        "v=2&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20S%3D65%20L%3D100&n=34&c=1"
        + "&wm=Osmosis&wp=CalciumBicarbonateModerate&we=0&wu=MilliSiemensPerCm&ay=Nitric60&ap=5.8&aw=7.6";

    private static CalculatorState OldDraft(string fragment = OldStartScreen)
    {
        CalculatorModel model = new();
        return CalculatorState.FromFragment(fragment, model.BuiltInNames).State!;
    }

    /// <summary>
    /// Six ordinary salts and one source of each micronutrient. The rest is on offer, unticked.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Selected_BeforeAnyChoice_IsTheUsualSalts()
    {
        CalculatorModel model = new();

        model.Selected.Should().BeEquivalentTo(
            "Calcium Nitrate Tetrahydrate",
            "Potassium Nitrate",
            "Potassium Dihydrogen Phosphate (MKP)",
            "Magnesium Sulfate Heptahydrate (MGS)",
            "Potassium Sulfate (SOP)",
            "Magnesium Nitrate Hexahydrate (MAG)",
            "EDTA Fe13%",
            "Manganese Sulfate Monohydrate",
            "Zinc Sulfate Monohydrate",
            "Copper Sulfate Pentahydrate",
            "Boric Acid",
            "Sodium Molybdate Dihydrate");
        model.BuiltInNames.Should().Contain(model.Selected, because: "a renamed salt would drop out unseen");
        model.BuiltInNames.Should().Contain(["Urea", "Potassium Chloride"], because: "they are still on offer");
    }

    /// <summary>
    /// No recipe on the start screen brings urea or chloride, every one lands on the five elements the
    /// target names, and none leaves the plant without sulfur although the target does not mention it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_OnTheStartScreen_GivesRecipesWithoutUreaOrChloride()
    {
        CalculatorModel model = new();

        model.Recalculate();

        model.TargetText.Should().Be("N=150 P=50 K=210 Ca=160 Mg=50 L=100");
        model.Recipes.Should().NotBeEmpty(because: model.Error);
        foreach (RecipeView recipe in model.Recipes)
        {
            recipe.Mix.Select(f => f.Name.Value).Should().NotContain(["Urea", "Urea Phosphate (UP)", "Potassium Chloride"]);
            recipe.InTank.Nitrogen.Amine.Should().Be(0);
            recipe.InTank.Chlorine.Value.Should().Be(0);
            recipe.InTank.Nitrogen.Value.Should().BeApproximately(150, 1.5);
            recipe.InTank.Phosphorus.Value.Should().BeApproximately(50, 0.5);
            recipe.InTank.Potassium.Value.Should().BeApproximately(210, 2.1);
            recipe.InTank.Calcium.Value.Should().BeApproximately(160, 1.6);
            recipe.InTank.Magnesium.Value.Should().BeApproximately(50, 0.5);
            recipe.InTank.Sulfur.Value.Should().BeGreaterThan(20);
            recipe.Concentrate!.HasWarnings.Should().BeFalse();
        }
    }

    /// <summary>
    /// The page saves itself on the first visit, so everybody who ever opened it has the old start screen
    /// stored. Nobody chose it, so it gives way to the new one, on a bare address and on a reload alike.
    /// </summary>
    /// <param name="fragment">What the address carries.</param>
    [Theory]
    [InlineData(null)]
    [InlineData(OldStartScreen)]
    [Trait("Category", "Unit")]
    public void Open_ForTheOldStartScreenNobodyTouched_ShowsTheNewOne(string? fragment)
    {
        CalculatorModel page = new();

        page.Open(fragment, OldDraft()).Should().BeTrue();

        page.Selected.Should().BeEquivalentTo(new CalculatorModel().Selected);
        page.TargetText.Should().Be(new CalculatorModel().TargetText);
        page.IsSharedLink.Should().BeFalse();
    }

    /// <summary>
    /// One number changed makes it the grower's own setup, and that comes back exactly, urea included.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_ForAnOldSetupSomebodyEdited_KeepsEveryTick()
    {
        string edited = OldStartScreen.Replace("N%3D150", "N%3D151", StringComparison.Ordinal);
        CalculatorModel page = new();

        page.Open(fragment: null, OldDraft(edited));

        page.TargetFields["N"].Should().Be(151);
        page.Selected.Should().BeEquivalentTo(page.BuiltInNames);
    }

    /// <summary>
    /// The old start screen sent as a link is somebody pointing at it, so it opens as it was.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_ForALinkToTheOldStartScreen_OpensIt()
    {
        CalculatorModel page = new();

        page.Open(OldStartScreen, saved: null);

        page.Selected.Should().BeEquivalentTo(page.BuiltInNames);
        page.TargetFields["S"].Should().Be(65);
    }
}
