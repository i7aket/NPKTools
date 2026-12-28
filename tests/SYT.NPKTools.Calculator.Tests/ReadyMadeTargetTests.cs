using AwesomeAssertions;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Nutrients;
using SYT.NPKTools.Recipes;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers choosing a ready-made target, and telling one from figures of the grower's own.
/// </summary>
public class ReadyMadeTargetTests
{
    public static TheoryData<string> Presets => [.. TargetPreset.All.Select(preset => preset.Id)];

    /// <summary>
    /// The promise of a ready-made target: with the salts ticked from the start and pure water it comes out exactly,
    /// with nothing missing, nothing harmful, and a concentrate that stays clear.
    /// </summary>
    /// <param name="id">The preset.</param>
    [Theory]
    [MemberData(nameof(Presets))]
    [Trait("Category", "Unit")]
    public void ChoosePreset_OnTheShelfItOpensWith_IsMetExactly(string id)
    {
        CalculatorModel model = new();

        model.ChoosePreset(id);
        model.Recalculate();

        model.ChosenPreset!.Id.Should().Be(id);
        RecipeView recipe = model.Recipes[0];
        recipe.Found.Status.Should().Be(RecipeStatus.Exact);
        recipe.Found.Warnings.Should().BeEmpty();
        recipe.Absent.Should().BeEmpty();
        recipe.Concentrate!.HasWarnings.Should().BeFalse();
    }

    /// <summary>A preset replaces the whole target, a zero of the grower's included, and leaves the reservoir alone.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ChoosePreset_ReplacesTheTargetAndKeepsTheReservoir()
    {
        CalculatorModel model = new() { TargetText = "N=99 S=0 Na=5 L=12.5" };

        model.ChoosePreset("Tomato");

        model.Liters.Should().Be(12.5);
        model.TargetFields["N"].Should().Be(227);
        model.TargetFields["S"].Should().BeNull();
        model.TargetFields["Na"].Should().BeNull();
    }

    /// <summary>The page has no "Your own" to choose, but a stale tab may send anything.</summary>
    /// <param name="id">What came in.</param>
    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("Nobody")]
    [Trait("Category", "Unit")]
    public void ChoosePreset_ForAnUnknownOne_ChangesNothing(string? id)
    {
        CalculatorModel model = new() { TargetText = "N=99 L=10" };

        model.ChoosePreset(id);

        model.TargetText.Should().Be("N=99 L=10");
    }

    /// <summary>One figure changed, or a zero where the preset leaves sulfur open, and it is a target of your own.</summary>
    /// <param name="symbol">The element.</param>
    /// <param name="ppm">What it is changed to.</param>
    [Theory]
    [InlineData("N", 151.0)]
    [InlineData("S", 0.0)]
    [InlineData("Mo", null)]
    [Trait("Category", "Unit")]
    public void ChosenPreset_AfterAnEdit_IsNone(string symbol, double? ppm)
    {
        CalculatorModel model = new();
        model.ChosenPreset.Should().Be(TargetPreset.Starter);

        model.TargetFields[symbol] = ppm;

        model.ChosenPreset.Should().BeNull();
    }

    /// <summary>A link carries the figures, so it opens as the preset whatever the size of the reservoir.</summary>
    /// <param name="id">The preset.</param>
    [Theory]
    [MemberData(nameof(Presets))]
    [Trait("Category", "Unit")]
    public void ChosenPreset_AfterALink_IsStillKnown(string id)
    {
        CalculatorModel sender = new() { Liters = 12.5 };
        sender.ChoosePreset(id);
        CalculatorModel receiver = new();

        receiver.Open(sender.Capture().ToFragment(), saved: null).Should().BeTrue();

        receiver.ChosenPreset!.Id.Should().Be(id);
        receiver.Liters.Should().Be(12.5);
    }
}
