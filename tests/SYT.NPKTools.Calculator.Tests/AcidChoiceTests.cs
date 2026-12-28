using AwesomeAssertions;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Nutrients;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers the acid being the grower's choice and nobody else's.
/// </summary>
/// <remarks>
/// A dose is worked out for one bottle. Pour the same volume from a stronger one and the water is
/// over-acidified, so a strength the grower never picked must not reach the screen.
/// </remarks>
public class AcidChoiceTests
{
    private static CalculatorModel HardWater() => new()
    {
        Mode = WaterInputMode.Conductivity,
        WaterEc = 0.471,
        AcidEnabled = true,
    };

    /// <summary>
    /// Switching acidification on does not pick a bottle, so there is no dose and nothing is deducted.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_BeforeAnAcidIsChosen_PlansNoDose()
    {
        CalculatorModel model = HardWater();

        model.Recalculate();

        model.AcidId.Should().BeNull();
        model.Alkalinity.Should().BeGreaterThan(0);
        model.Acid.Should().BeNull();
        model.Recipes.Should().NotBeEmpty(because: model.Error);
    }

    /// <summary>
    /// An acid this version does not know is nobody's nitric 60%, nor whatever the page had before.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_ForALinkWithAnUnknownAcid_ChoosesNone()
    {
        CalculatorModel model = HardWater();
        model.AcidId = Acid.Phosphoric85.Id;

        model.Open("v=2&t=N%3D150%20L%3D50&wm=Conductivity&we=0.471&ae=1&ay=Citric50", saved: null);
        model.Recalculate();

        model.AcidEnabled.Should().BeTrue();
        model.AcidId.Should().BeNull();
        model.Acid.Should().BeNull();
    }

    /// <summary>
    /// The same id set directly, which is the other way into the calculation.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_ForAnUnknownAcid_PlansNoDose()
    {
        CalculatorModel model = HardWater();
        model.AcidId = "Citric50";

        model.Recalculate();

        model.Acid.Should().BeNull();
    }

    /// <summary>
    /// Every link written so far names nitric 60%, chosen or not. Only one with the acid switched on means it.
    /// </summary>
    /// <param name="enabled">The part of the link that says whether acidification was on.</param>
    /// <param name="expected">The acid that should be chosen.</param>
    [Theory]
    [InlineData("", null)]
    [InlineData("&ae=1", "Nitric60")]
    [Trait("Category", "Unit")]
    public void Open_ForAnOldLink_KeepsTheAcidOnlyWhenItWasInUse(string enabled, string? expected)
    {
        CalculatorModel model = new();

        model.Open($"v=2&t=N%3D150%20L%3D50&wm=Conductivity&we=0.471{enabled}&ay=Nitric60", saved: null);

        model.AcidId.Should().Be(expected);
    }

    /// <summary>
    /// The limits of Regulation (EU) 2019/1148, Annex I, column 2. At the limit itself nothing is restricted.
    /// </summary>
    /// <param name="kind">The acid.</param>
    /// <param name="percent">Its strength.</param>
    /// <param name="expected">The limit it is over, or null.</param>
    [Theory]
    [InlineData(AcidKind.Nitric, 3, null)]
    [InlineData(AcidKind.Nitric, 3.1, 3d)]
    [InlineData(AcidKind.Nitric, 60, 3d)]
    [InlineData(AcidKind.Sulfuric, 15, null)]
    [InlineData(AcidKind.Sulfuric, 15.1, 15d)]
    [InlineData(AcidKind.Sulfuric, 98, 15d)]
    [InlineData(AcidKind.Phosphoric, 85, null)]
    [Trait("Category", "Unit")]
    public void EuLimitPercent_IsTheLimitTheAcidIsOver(AcidKind kind, double percent, double? expected)
    {
        CalculatorModel.EuLimitPercent(new Acid(kind, percent, 1.2)).Should().Be(expected);
    }
}
