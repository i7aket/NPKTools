using AwesomeAssertions;
using SYT.NPKTools.Blazor;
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
    // Written by earlier versions on a first visit, with nothing touched: the whole catalogue, and later the
    // usual salts with pure calcium nitrate, before the greenhouse bag was on offer.
    private const string OldStartScreen =
        "v=2&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20S%3D65%20L%3D100&n=34&c=1"
        + "&wm=Osmosis&wp=CalciumBicarbonateModerate&we=0&wu=MilliSiemensPerCm&ay=Nitric60&ap=5.8&aw=7.6";

    private const string LaterStartScreen =
        "v=2&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20L%3D100"
        + "&n=34&x=0.1.2.4.5.7.9.11.12.13.14.17.19.20.21.22.26.28.29.30.31.32&c=1"
        + "&wm=Osmosis&wp=CalciumBicarbonateModerate&we=0&wu=MilliSiemensPerCm&ap=5.8&aw=7.6";

    private static CalculatorState OldDraft(string fragment) => CalculatorState.FromFragment(fragment).State!;

    /// <summary>
    /// Six ordinary salts and one source of each micronutrient. The rest is on offer, unticked.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Selected_BeforeAnyChoice_IsTheUsualSalts()
    {
        CalculatorModel model = new();

        model.Selected.Should().BeEquivalentTo(
            "Calcium Nitrate, Greenhouse Grade (15.5% N, 19% Ca)",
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
    /// target names, and none leaves the plant without sulfur although the target does not mention it. Nor without
    /// iron or any other micronutrient: the first recipe somebody sees has to be one they can grow with.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_OnTheStartScreen_GivesRecipesWithoutUreaOrChloride()
    {
        CalculatorModel model = new();

        model.Recalculate();

        model.TargetText.Should().Be("N=150 P=50 K=210 Ca=160 Mg=50 Fe=1.4 Cu=0.05 Mn=0.55 Zn=0.33 B=0.33 Mo=0.05 L=100");
        model.Recipes.Should().NotBeEmpty(because: model.Error);
        foreach (RecipeView recipe in model.Recipes)
        {
            recipe.Mix.Select(f => f.Name.Value).Should().NotContain(["Urea", "Urea Phosphate (UP)", "Potassium Chloride"]);
            recipe.InTank.Nitrogen.Amide.Should().Be(0);
            recipe.InTank.Chlorine.Value.Should().Be(0);
            recipe.InTank.Nitrogen.Value.Should().BeApproximately(150, 1.5);
            recipe.InTank.Phosphorus.Value.Should().BeApproximately(50, 0.5);
            recipe.InTank.Potassium.Value.Should().BeApproximately(210, 2.1);
            recipe.InTank.Calcium.Value.Should().BeApproximately(160, 1.6);
            recipe.InTank.Magnesium.Value.Should().BeApproximately(50, 0.5);
            recipe.InTank.Sulfur.Value.Should().BeGreaterThan(20);
            recipe.Absent.Should().BeEmpty();
            recipe.Concentrate!.HasWarnings.Should().BeFalse();
        }
    }

    /// <summary>
    /// The page saves itself on the first visit, so everybody who ever opened it has the old start screen
    /// stored. Nobody chose it, so it gives way to the new one, on a bare address and on a reload alike.
    /// </summary>
    /// <param name="fragment">What the address carries.</param>
    /// <param name="stored">What the browser remembers.</param>
    [Theory]
    [InlineData(null, OldStartScreen)]
    [InlineData(OldStartScreen, OldStartScreen)]
    [InlineData(null, LaterStartScreen)]
    [InlineData(LaterStartScreen, LaterStartScreen)]
    [Trait("Category", "Unit")]
    public void Open_ForTheOldStartScreenNobodyTouched_ShowsTheNewOne(string? fragment, string stored)
    {
        CalculatorModel page = new();

        page.Open(fragment, OldDraft(stored)).Should().BeTrue();

        page.Selected.Should().BeEquivalentTo(new CalculatorModel().Selected);
        page.TargetText.Should().Be(new CalculatorModel().TargetText);
        page.IsSharedLink.Should().BeFalse();
    }

    /// <summary>
    /// Somebody who has the pure salt and ticks it in place of the bag ends up with the ticks of the later old
    /// start screen. That is a choice, and a reload must not hand them the bag's recipe for it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_ForThePureSaltTickedOnPurpose_KeepsIt()
    {
        CalculatorModel before = new();
        before.Selected.Remove("Calcium Nitrate, Greenhouse Grade (15.5% N, 19% Ca)").Should().BeTrue();
        before.Selected.Add("Calcium Nitrate, Pure Tetrahydrate (11.9% N, 17% Ca)");

        CalculatorModel after = new();
        after.Open(before.Capture().ToFragment(), CalculatorState.FromJson(before.Capture().ToJson()));

        after.Selected.Should().BeEquivalentTo(before.Selected);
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
        page.Capture().Salts.Should().BeEquivalentTo(LegacyCatalogue.Salts.Select(salt => salt.Id));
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

        page.Capture().Salts.Should().BeEquivalentTo(LegacyCatalogue.Salts.Select(salt => salt.Id));
        page.TargetFields["S"].Should().Be(65);
    }
}
