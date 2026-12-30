using AwesomeAssertions;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Catalog;
using SYT.NPKTools.Fertilizers;
using Xunit;
using static SYT.NPKTools.Calculator.Tests.OwnBags;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers a grower's own fertilizers surviving a file, a link, and an older link that has none.
/// </summary>
public class OwnFertilizerStateTests
{
    // Everything a label can say, tildes and all.
    private static readonly FertilizerDefinition Liquid = Bag(
        "Iron ~6%; liquid",
        new("Fe", LabelBasis.Element, 6, "DTPA"),
        new("Fe", LabelBasis.Element, 0.5),
        new("K", LabelBasis.Oxide, 1.25)) with
    {
        Kind = FertilizerKind.Liquid,
        DensityKgPerL = 1.3,
        SolubilityGPerL = 312.5,
        Tank = ConcentrateType.B,
    };

    private static CalculatorModel ThroughAFile(CalculatorModel model)
    {
        CalculatorModel read = new();
        read.Apply(CalculatorState.FromJson(model.Capture().ToJson())!).Should().BeTrue();
        return read;
    }

    /// <summary>A file keeps the whole label, with the brand and the source, and the ones that are not ticked.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ToJson_ThenApply_KeepsEverything()
    {
        CalculatorModel written = new();
        FertilizerDefinition kno3 = written.Keep(Kno3() with { Brand = "Yara", Source = "https://example.com", CheckedOn = new(2026, 12, 1) });
        FertilizerDefinition iron = written.Keep(Liquid);
        written.Selected.Remove(kno3.Name);

        CalculatorModel read = ThroughAFile(written);

        read.Own.Should().BeEquivalentTo([kno3, iron], o => o.WithStrictOrdering());
        read.Selected.Should().BeEquivalentTo(written.Selected);
    }

    /// <summary>
    /// A link carries every ticked one, label and all. Those left out of the recipe stay at home, or somebody with fifty
    /// bags would have an address nobody can paste.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ToFragment_CarriesTheTickedOnesOnly()
    {
        CalculatorModel written = new();
        FertilizerDefinition iron = written.Keep(Liquid), kno3 = written.Keep(Kno3());
        written.Keep(Kcl());
        written.Selected.Remove("Shop KCl");

        CalculatorModel read = new();
        read.Open(written.Capture().ToFragment(), saved: null).Should().BeTrue();

        read.Own.Should().BeEquivalentTo([iron, kno3], o => o.WithStrictOrdering());
        read.Selected.Should().BeEquivalentTo(written.Selected);
        written.Capture().ToFragment().Should().NotContain("KCl");
    }

    /// <summary>
    /// A link written before custom salts existed still opens, and brings none.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void FromFragment_ForALinkWithoutOwnSalts_StillOpens()
    {
        (CalculatorState? read, _) = CalculatorState.FromFragment("v=1&t=N%3D150%20L%3D50");

        read.Should().NotBeNull();
        read!.Fertilizers.Should().BeEmpty();
    }

    /// <summary>
    /// A bag in a link that makes no sense, or was cut off, is reported and not read as something else.
    /// </summary>
    /// <param name="entry">The bag as the link has it.</param>
    [Theory]
    [InlineData("own-1~Bag~s~~A~K:380~~")]
    [InlineData("own-1~Bag~s~~A~K:3x~~")]
    [InlineData("own-1~Bag~s~~A~K~~")]
    [InlineData("own-1~Bag~s~~A~Unobtainium:3~~")]
    [InlineData("own-1~Bag~s~~A~Fe.o:3~~")]
    [InlineData("own-1~Bag~s~~A~K:38~Zz9~")]
    [InlineData("own-1~Bag~s~~A~K:38")]
    [InlineData("own-1")]
    [InlineData("")]
    [Trait("Category", "Unit")]
    public void Open_ForAnUnusableBagInALink_SaysSo(string entry)
    {
        CalculatorModel page = new();

        page.Open("v=3&t=N%3D150%20L%3D50&s=potassium-nitrate&f=" + Uri.EscapeDataString(entry) + "&n=2", saved: null).Should().BeFalse();

        page.Own.Should().BeEmpty();
        page.Capture().Salts.Should().Equal("potassium-nitrate");
    }

    /// <summary>Applying twice does not stack duplicates.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Apply_Twice_DoesNotAccumulate()
    {
        CalculatorModel written = new();
        written.Keep(Kno3());
        CalculatorState state = written.Capture();

        CalculatorModel read = new();
        read.Apply(state);
        read.Apply(state);

        read.Own.Should().ContainSingle();
    }

    /// <summary>
    /// The grower's own beside what came with somebody's setup: the same bag is there once, another one of the same name
    /// gets a number after it, and the recipe goes on using what it did.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void KeepBeside_KeepsBothAndTheTicks()
    {
        CalculatorModel sender = new();
        sender.Keep(Kno3());
        sender.Keep(Kcl("Feed"));
        FertilizerDefinition[] mine =
        [
            Kno3() with { Id = "mine-1", Brand = "Yara" },
            Kno3("Feed") with { Id = "mine-2" },
        ];

        CalculatorModel page = new();
        page.Open(sender.Capture().ToFragment(), saved: null);
        page.KeepBeside(mine);

        page.Own.Select(own => (own.Id, own.Name, own.Formula)).Should().Equal(
            ("mine-1", "Shop KNO3", "KNO3"), ("mine-2", "Feed", "KNO3"), (sender.Own[1].Id, "Feed (2)", "KCl"));
        page.Selected.Should().Contain(["Shop KNO3", "Feed (2)"]).And.NotContain("Feed");
    }
}
