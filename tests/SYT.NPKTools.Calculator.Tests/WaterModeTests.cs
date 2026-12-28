using AwesomeAssertions;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Nutrients;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers the four ways a grower can describe their water.
/// </summary>
public class WaterModeTests
{
    /// <summary>
    /// Reverse osmosis is the default, and it deducts nothing.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_InOsmosisMode_LeavesTheTargetAlone()
    {
        CalculatorModel model = new();

        model.Recalculate();

        model.Mode.Should().Be(WaterInputMode.Osmosis);
        model.WaterProfile.Calcium.Value.Should().Be(0);
        model.Alkalinity.Should().Be(0);
    }

    /// <summary>
    /// A meter reading produces an analysis whose conductivity matches it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_InConductivityMode_MatchesTheReading()
    {
        CalculatorModel model = new()
        {
            Mode = WaterInputMode.Conductivity,
            WaterPresetId = WaterPreset.CalciumBicarbonateModerate.Id,
            WaterEc = 0.45,
            WaterEcUnit = EcUnit.MilliSiemensPerCm,
        };

        model.Recalculate();

        model.WaterEstimate.Should().NotBeNull();
        model.WaterEstimate!.Feasible.Should().BeTrue();
        model.WaterProfile.EstimateConductivity().MicroSiemensPerCm
            .Should().BeApproximately(450, 5);
        model.WaterProfile.Calcium.Value.Should().BeGreaterThan(20);
    }

    /// <summary>
    /// A ppm meter says the same thing on a different scale. 0.45 mS/cm is 225 on the 500 scale and
    /// 315 on the 700 scale, and all three must land on the same water.
    /// </summary>
    /// <param name="unit">The scale the reading is in.</param>
    /// <param name="reading">The reading on that scale.</param>
    [Theory]
    [InlineData(EcUnit.MilliSiemensPerCm, 0.45)]
    [InlineData(EcUnit.Ppm500, 225)]
    [InlineData(EcUnit.Ppm700, 315)]
    [Trait("Category", "Unit")]
    public void Recalculate_AcrossEcUnits_DescribesTheSameWater(EcUnit unit, double reading)
    {
        CalculatorModel model = new()
        {
            Mode = WaterInputMode.Conductivity,
            WaterPresetId = WaterPreset.CalciumBicarbonateModerate.Id,
            WaterEc = reading,
            WaterEcUnit = unit,
        };

        model.Recalculate();

        model.WaterProfile.EstimateConductivity().MicroSiemensPerCm
            .Should().BeApproximately(450, 5);
    }

    /// <summary>
    /// Drop tests are honoured exactly, and the mode is what decides whether they are read at all —
    /// values left over from a previous mode must not leak into this one.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_InConductivityMode_IgnoresHardnessEnteredForTheOtherMode()
    {
        CalculatorModel model = new()
        {
            Mode = WaterInputMode.Conductivity,
            WaterPresetId = WaterPreset.CalciumBicarbonateModerate.Id,
            WaterEc = 0.45,
            WaterGh = 2,
            WaterKh = 1,
        };

        model.Recalculate();

        model.WaterProfile.GeneralHardness().Should().BeGreaterThan(5);
    }

    /// <summary>
    /// With the tests read, both come back out of the estimate unchanged.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_WithTests_HonoursThem()
    {
        CalculatorModel model = new()
        {
            Mode = WaterInputMode.ConductivityWithTests,
            WaterPresetId = WaterPreset.CalciumBicarbonateModerate.Id,
            WaterEc = 0.45,
            WaterGh = 9,
            WaterKh = 7,
        };

        model.Recalculate();

        model.WaterProfile.GeneralHardness().Should().BeApproximately(9, 0.1);
        model.WaterProfile.CarbonateHardness().Should().BeApproximately(7, 0.1);
    }

    /// <summary>
    /// A typed-in analysis is used as typed, with no estimate involved.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_InAnalysisMode_UsesTheTypedFigures()
    {
        CalculatorModel model = new() { Mode = WaterInputMode.Analysis };
        model.Water["Ca"] = 42;

        model.Recalculate();

        model.WaterProfile.Calcium.Value.Should().Be(42);
        model.WaterEstimate.Should().BeNull();
    }

    /// <summary>
    /// Picking a water type puts that type's own conductivity in the reading. Without it the choice
    /// does nothing visible: the reading starts at zero, so the estimate is all zeros.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void SeedReadingFromPreset_FillsTheReadingWithThePresetsOwnConductivity()
    {
        CalculatorModel model = new()
        {
            Mode = WaterInputMode.Conductivity,
            WaterPresetId = WaterPreset.CalciumBicarbonateModerate.Id,
        };

        model.SeedReadingFromPreset();
        model.Recalculate();

        model.WaterEc.Should().BeApproximately(0.47, 0.01);
        model.WaterProfile.Calcium.Value.Should().BeApproximately(55, 2);
    }

    /// <summary>
    /// Switching type again moves the reading, because the one showing was the previous type's
    /// suggestion rather than anything the grower measured.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void SeedReadingFromPreset_FollowsAChangeOfType()
    {
        CalculatorModel model = new() { Mode = WaterInputMode.Conductivity };
        model.WaterPresetId = WaterPreset.SoftLowAlkalinity.Id;
        model.SeedReadingFromPreset();

        model.WaterPresetId = WaterPreset.CalciumBicarbonateHard.Id;
        model.SeedReadingFromPreset();

        model.WaterEc.Should().BeApproximately(0.89, 0.01);
    }

    /// <summary>
    /// A reading the grower typed is never overwritten — that is their meter, not a suggestion.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void SeedReadingFromPreset_LeavesATypedReadingAlone()
    {
        CalculatorModel model = new() { Mode = WaterInputMode.Conductivity, WaterEc = 0.63 };

        model.WaterPresetId = WaterPreset.CalciumBicarbonateHard.Id;
        model.SeedReadingFromPreset();

        model.WaterEc.Should().Be(0.63);
    }

    /// <summary>
    /// The suggestion is written in whichever scale the meter field is showing.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void SeedReadingFromPreset_UsesTheChosenScale()
    {
        CalculatorModel model = new()
        {
            Mode = WaterInputMode.Conductivity,
            WaterEcUnit = EcUnit.Ppm500,
            WaterPresetId = WaterPreset.CalciumBicarbonateModerate.Id,
        };

        model.SeedReadingFromPreset();

        model.WaterEc.Should().BeApproximately(235, 2);
    }

    /// <summary>
    /// Changing the scale rewrites the reading instead of reinterpreting it: 0.45 mS/cm left as it was
    /// would become 0.45 ppm, which is distilled water.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ChangeEcUnit_ConvertsTheReading()
    {
        CalculatorModel model = new() { Mode = WaterInputMode.Conductivity, WaterEc = 0.45 };

        model.ChangeEcUnit(EcUnit.Ppm500);
        model.WaterEc.Should().Be(225);

        model.ChangeEcUnit(EcUnit.Ppm700);
        model.WaterEc.Should().Be(315);

        model.ChangeEcUnit(EcUnit.MilliSiemensPerCm);
        model.WaterEc.Should().Be(0.45);
    }

    /// <summary>
    /// A reading survives a look at another scale and back. The figures are the ones that sit next to a
    /// preset's own, 235 and 330 ppm, or land on it once rounded.
    /// </summary>
    [Theory]
    [InlineData(EcUnit.Ppm500, 333, EcUnit.MilliSiemensPerCm)]
    [InlineData(EcUnit.Ppm500, 236, EcUnit.MilliSiemensPerCm)]
    [InlineData(EcUnit.Ppm500, 236, EcUnit.Ppm700)]
    [InlineData(EcUnit.Ppm700, 333, EcUnit.MilliSiemensPerCm)]
    [InlineData(EcUnit.Ppm700, 329, EcUnit.MilliSiemensPerCm)]
    [InlineData(EcUnit.Ppm700, 331, EcUnit.MilliSiemensPerCm)]
    [InlineData(EcUnit.Ppm700, 331, EcUnit.Ppm500)]
    [InlineData(EcUnit.MilliSiemensPerCm, 0.47, EcUnit.Ppm500)]
    [Trait("Category", "Unit")]
    public void ChangeEcUnit_ThereAndBack_KeepsTheReading(EcUnit unit, double reading, EcUnit other)
    {
        CalculatorModel model = new() { WaterEcUnit = unit, WaterEc = reading };

        model.ChangeEcUnit(other);
        double inBetween = model.WaterEc;
        model.ChangeEcUnit(unit);

        inBetween.Should().NotBe(reading);
        model.WaterEc.Should().Be(reading);
    }

    /// <summary>
    /// A typed reading is still the grower's own on another scale. Taken for a suggestion, 236 ppm would
    /// become the hard-water figure on picking that type, with twice the calcium that is in the water.
    /// </summary>
    [Theory]
    [InlineData(EcUnit.Ppm500, 236, EcUnit.MilliSiemensPerCm, 0.472)]
    [InlineData(EcUnit.Ppm500, 236, EcUnit.Ppm700, 330)]
    [InlineData(EcUnit.Ppm700, 329, EcUnit.MilliSiemensPerCm, 0.47)]
    [InlineData(EcUnit.Ppm700, 331, EcUnit.MilliSiemensPerCm, 0.473)]
    [InlineData(EcUnit.MilliSiemensPerCm, 0.47, EcUnit.Ppm500, 235)]
    [Trait("Category", "Unit")]
    public void SeedReadingFromPreset_AfterAChangeOfUnit_LeavesATypedReadingAlone(
        EcUnit unit, double reading, EcUnit other, double converted)
    {
        CalculatorModel model = new() { WaterEcUnit = unit, WaterEc = reading };

        model.ChangeEcUnit(other);
        model.WaterPresetId = WaterPreset.CalciumBicarbonateHard.Id;
        model.SeedReadingFromPreset();

        model.WaterEc.Should().Be(converted);
    }

    /// <summary>
    /// Clearing a converted reading gives the field back to the suggestions.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void SeedReadingFromPreset_AfterClearingAConvertedReading_SuggestsAgain()
    {
        CalculatorModel model = new() { WaterEc = 0.47 };
        model.ChangeEcUnit(EcUnit.Ppm500);

        model.WaterEc = 0;
        model.SeedReadingFromPreset();
        model.WaterEc.Should().Be(235);

        model.WaterPresetId = WaterPreset.CalciumBicarbonateHard.Id;
        model.SeedReadingFromPreset();
        model.WaterEc.Should().Be(446);
    }

    /// <summary>
    /// A suggested reading is still a suggestion on another scale, so picking a different water type
    /// goes on replacing it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ChangeEcUnit_OnASuggestedReading_LeavesItASuggestion()
    {
        foreach (WaterPreset preset in WaterPreset.All)
        {
            CalculatorModel model = new() { Mode = WaterInputMode.Conductivity, WaterPresetId = preset.Id };
            model.SeedReadingFromPreset();
            model.ChangeEcUnit(EcUnit.Ppm700);

            model.WaterPresetId = WaterPreset.CalciumBicarbonateModerate.Id;
            model.SeedReadingFromPreset();

            model.WaterEc.Should().BeApproximately(
                WaterPreset.CalciumBicarbonateModerate.NominalMicroSiemensPerCm * 0.7, 1);
        }
    }
}
