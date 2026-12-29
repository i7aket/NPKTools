using AwesomeAssertions;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Catalog;
using SYT.NPKTools.Fertilizers;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Puts fertilizers of the grower's own on the shelf of a test.
/// </summary>
internal static class OwnBags
{
    /// <summary>A bag as somebody typed it in, with nothing but a name and its figures.</summary>
    public static FertilizerDefinition Bag(string name, params LabelLine[] label) =>
        new() { Id = string.Empty, Name = name, Label = label };

    /// <summary>Potassium nitrate from the shop.</summary>
    public static FertilizerDefinition Kno3(string name = "Shop KNO3") =>
        Bag(name, new LabelLine("N-NO3", LabelBasis.Element, 13.854), new LabelLine("K", LabelBasis.Element, 38.672)) with
        {
            Formula = "KNO3",
            Tank = ConcentrateType.A,
        };

    /// <summary>Potassium chloride from the shop.</summary>
    public static FertilizerDefinition Kcl(string name = "Shop KCl") =>
        Bag(name, new LabelLine("K", LabelBasis.Element, 52.44), new LabelLine("Cl", LabelBasis.Element, 47.55)) with { Formula = "KCl" };

    /// <summary>Adds one, which has to work.</summary>
    /// <returns>It, as it is on the shelf.</returns>
    public static FertilizerDefinition Keep(this CalculatorModel model, FertilizerDefinition bag, string? replaces = null)
    {
        model.TryKeep(bag, replaces, out FertilizerProblem? problem).Should().BeTrue(because: problem?.Message);
        return model.Own.Single(own => own.Name == bag.Name.Trim());
    }
}
