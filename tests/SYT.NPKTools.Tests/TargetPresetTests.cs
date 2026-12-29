using AwesomeAssertions;
using SYT.NPKTools.Nutrients;
using Xunit;

namespace SYT.NPKTools.Tests;

/// <summary>
/// Covers the figures of the ready-made targets against what their sources print, in the units they print it in.
/// </summary>
public class TargetPresetTests
{
    private static readonly PpmTargetParser Parser = new();

    // IUPAC 2021, written out so that a wrong mass in the library cannot agree with itself.
    private const double N = 14.007, P = 30.974, K = 39.098, Ca = 40.078, Mg = 24.305;

    /// <summary>
    /// Page 31 gives mL of molar stock per litre: 1 of KH2PO4, 5 of KNO3, 5 of Ca(NO3)2 and 2 of MgSO4. The
    /// micronutrients are printed there in ppm.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Hoagland_IsSolutionOneOfThe1950Circular()
    {
        PpmTarget target = Parser.Parse(TargetPreset.Hoagland.Elements);

        target.N.Value.Should().BeApproximately((5 + 2 * 5) * N, 0.5);
        target.P.Value.Should().BeApproximately(1 * P, 0.5);
        target.K.Value.Should().BeApproximately((1 + 5) * K, 0.5);
        target.Ca.Value.Should().BeApproximately(5 * Ca, 0.5);
        target.Mg.Value.Should().BeApproximately(2 * Mg, 0.5);
        target.B.Value.Should().Be(0.5);
        target.Mn.Value.Should().Be(0.5);
        target.Zn.Value.Should().Be(0.05);
        target.Cu.Value.Should().Be(0.02);
        target.Mo.Value.Should().Be(0.01);
        target.Fe.Value.Should().Be(1.4, because: "the page gives no level, so it is the rose of Eurofins table 6: 1400 ppb");
    }

    /// <summary>
    /// Page 56 gives mmol/L, 1.2 of the nitrogen as ammonium, and µmol/L for the micronutrients.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Tomato_IsTheEurofinsNutrientSolutionForAnInertSubstrate()
    {
        PpmTarget target = Parser.Parse(TargetPreset.Tomato.Elements);

        target.N.Value.Should().BeApproximately((15 + 1.2) * N, 0.5);
        target.P.Value.Should().BeApproximately(1.5 * P, 0.6, because: "the page prints 47 for 46.5");
        target.K.Value.Should().BeApproximately(9.5 * K, 0.5);
        target.Ca.Value.Should().BeApproximately(5.4 * Ca, 0.5);
        target.Mg.Value.Should().BeApproximately(2.4 * Mg, 0.5);
        target.Fe.Value.Should().BeApproximately(0.015 * 55.845, 0.005);
        target.Mn.Value.Should().BeApproximately(0.010 * 54.938, 0.005);
        target.Zn.Value.Should().BeApproximately(0.005 * 65.38, 0.005);
        target.B.Value.Should().BeApproximately(0.030 * 10.81, 0.005);
        target.Cu.Value.Should().BeApproximately(0.00075 * 63.546, 0.005);
        target.Mo.Value.Should().BeApproximately(0.0005 * 95.95, 0.005);
    }

    /// <summary>
    /// No source has been read for Steiner. What can be checked is that the figures describe a solution: with the 112 ppm
    /// of sulfur quoted beside them, cations and anions come to the same.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Steiner_IsElectricallyNeutralWithItsSulfur()
    {
        PpmTarget target = Parser.Parse(TargetPreset.Steiner.Elements);

        double cations = target.K.Value / K + 2 * target.Ca.Value / Ca + 2 * target.Mg.Value / Mg;
        double anions = target.N.Value / N + target.P.Value / P + 2 * 112 / 32.06;

        cations.Should().BeApproximately(20, 0.15);
        anions.Should().BeApproximately(20, 0.15);
    }

    /// <summary>
    /// Table 6 of the Eurofins manual, page 33, in ppb. The highest of rose, potting plants and tomato.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void StarterAndSteiner_TakeTheHighestMicronutrientsOfEurofinsTable6()
    {
        foreach (TargetPreset preset in new[] { TargetPreset.Starter, TargetPreset.Steiner })
        {
            PpmTarget target = Parser.Parse(preset.Elements);

            target.Fe.Value.Should().BeApproximately(1.400, 0.005, because: $"{preset.Id}: rose");
            target.Mn.Value.Should().BeApproximately(0.550, 0.005, because: $"{preset.Id}: tomato");
            target.Zn.Value.Should().BeApproximately(0.327, 0.005, because: $"{preset.Id}: tomato");
            target.B.Value.Should().BeApproximately(0.330, 0.005, because: $"{preset.Id}: tomato");
            target.Cu.Value.Should().BeApproximately(0.050, 0.005, because: $"{preset.Id}: rose and tomato");
            target.Mo.Value.Should().BeApproximately(0.048, 0.005, because: $"{preset.Id}: all three");
        }
    }

    /// <summary>
    /// The identifiers are what a page or a file keeps, the starter comes first, and only figures that were read
    /// somewhere name a source. None names sulfur, which would put an exact recipe out of reach.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void All_ListsThePresetsAndOwnsUpToTheGuidelines()
    {
        TargetPreset.All.Select(preset => preset.Id).Should().Equal("Starter", "Hoagland", "Steiner", "Tomato");
        TargetPreset.All.Where(preset => preset.Source is null).Select(preset => preset.Id).Should().Equal("Starter", "Steiner");
        TargetPreset.All.Should().OnlyContain(preset => Parser.Parse(preset.Elements).Unset.Contains("S"));
    }
}
