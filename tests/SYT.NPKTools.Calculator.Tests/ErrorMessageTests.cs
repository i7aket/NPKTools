using AwesomeAssertions;
using SYT.NPKTools.Blazor;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers the app owning its own error messages.
/// </summary>
/// <remarks>
/// The model used to surface exception text straight from the library, which is written for developers
/// and exists only in English. A grower needs a sentence they can act on, in their own language, so the
/// app names the failure and translates it itself.
/// </remarks>
public class ErrorMessageTests
{
    /// <summary>A malformed target names the failure rather than passing the exception through.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TargetText_WhenMalformed_SetsAKeyNotLibraryProse()
    {
        CalculatorModel model = new();

        model.TargetText = "N=oops K=210";

        model.ErrorKey.Should().Be("error.target.unreadable");
    }

    /// <summary>An empty shelf is its own failure, distinct from a malformed target.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_WithNoSaltsSelected_SetsItsOwnKey()
    {
        CalculatorModel model = new();
        model.Selected.Clear();

        model.Recalculate();

        model.ErrorKey.Should().Be("error.shelf.empty");
    }

    /// <summary>A target the shelf cannot reach at all is a third, different failure.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_WhenNothingSuppliesAnElement_SetsTheUncoveredKey()
    {
        CalculatorModel model = new() { TargetText = "Fe=2 L=100" };
        model.Selected.Clear();
        model.Selected.Add("Potassium Nitrate");

        model.Recalculate();

        model.ErrorKey.Should().Be("error.recipe.uncovered");
    }

    /// <summary>A working setup reports nothing.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_WhenItWorks_HasNoError()
    {
        CalculatorModel model = new();

        model.Recalculate();

        model.ErrorKey.Should().BeNull();
    }

    /// <summary>
    /// Fixing a malformed target clears the failure rather than leaving it on screen.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TargetText_WhenCorrected_ClearsTheKey()
    {
        CalculatorModel model = new();
        model.TargetText = "N=oops";
        model.ErrorKey.Should().NotBeNull();

        model.TargetText = "N=150 K=210 L=100";

        model.ErrorKey.Should().BeNull();
    }

    /// <summary>
    /// Water that already supplies the target is an answer, not a failure: no error, no recipe card with an
    /// empty table, and a flag the page turns into a sentence.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_WhenTheWaterCoversTheTarget_SaysThereIsNothingToAdd()
    {
        CalculatorModel model = new() { TargetText = "Ca=50 Mg=15 L=100", Mode = WaterInputMode.Analysis };
        model.Water["Ca"] = 60;
        model.Water["Mg"] = 20;

        model.Recalculate();

        model.NothingToAdd.Should().BeTrue();
        model.ErrorKey.Should().BeNull();
        model.Recipes.Should().BeEmpty();

        model.TargetText = "N=150 P=50 K=210 Ca=160 Mg=50 S=65 L=100";
        model.Mode = WaterInputMode.Osmosis;
        model.Recalculate();

        model.NothingToAdd.Should().BeFalse(because: "it must not outlive the target it was about");
        model.Recipes.Should().NotBeEmpty();
    }

    /// <summary>
    /// A grower with hard water who asked for iron must not be told there is nothing to weigh out: what is ticked
    /// is weighed, and what no ticked salt supplies is named.
    /// </summary>
    /// <param name="target">The target.</param>
    /// <param name="iron">Iron in the water, which also carries Ca 60 and Mg 20.</param>
    /// <param name="weighed">The elements the recipe brings up to the target.</param>
    /// <param name="missing">The elements to name.</param>
    [Theory]
    [InlineData("Ca=50 Mg=15 Fe=2 L=100", 0, "Fe", "")]
    [InlineData("Ca=50 Mg=15 Fe=2 L=100", 0.5, "Fe", "")]
    [InlineData("Fe=2 Mn=1 L=100", 0, "Fe Mn", "")]
    [InlineData("Cu=0.1 Zn=0.5 B=0.5 Mo=0.05 Si=1 Se=0.01 L=100", 0, "Cu Zn B Mo", "Si, Se")]
    [Trait("Category", "Unit")]
    public void Recalculate_WhenOnlyMicronutrientsAreShort_WeighsThemInsteadOfNothingToAdd(
        string target, double iron, string weighed, string missing)
    {
        CalculatorModel model = new() { TargetText = target, Mode = WaterInputMode.Analysis };
        model.Water["Ca"] = 60;
        model.Water["Mg"] = 20;
        model.Water["Fe"] = iron;

        model.Recalculate();

        model.NothingToAdd.Should().BeFalse();
        string.Join(", ", model.UncoveredElements).Should().Be(missing);
        foreach (string element in weighed.Split(' '))
        {
            model.Recipes[0].Found.Elements.Single(e => e.Element == element).Deviation.Should().BeApproximately(0, 0.005);
        }

        model.TargetText = "Ca=50 Mg=15 L=100";
        model.Recalculate();

        model.UncoveredElements.Should().BeEmpty(because: "they must not outlive the target they were about");
        model.NothingToAdd.Should().BeTrue();
    }

    /// <summary>Iron the water does carry counts: then there really is nothing to add.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_WhenTheWaterCoversTheMicronutrientsToo_SaysThereIsNothingToAdd()
    {
        CalculatorModel model = new() { TargetText = "Ca=50 Fe=2 L=100", Mode = WaterInputMode.Analysis };
        model.Water["Ca"] = 60;
        model.Water["Fe"] = 2;

        model.Recalculate();

        model.NothingToAdd.Should().BeTrue();
        model.UncoveredElements.Should().BeEmpty();
    }

    /// <summary>A target that asks for nothing is not one the water covers: the page asks for a target.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_ForAnEmptyTarget_DoesNotSayTheWaterCoversIt()
    {
        CalculatorModel model = new() { TargetText = "L=100" };

        model.Recalculate();

        model.TargetIsEmpty.Should().BeTrue();
        model.NothingToAdd.Should().BeFalse();
        model.ErrorKey.Should().BeNull();
    }
}
