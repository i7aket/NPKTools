using AwesomeAssertions;
using SYT.NPKTools.Nutrients;
using Xunit;

namespace SYT.NPKTools.Tests;

/// <summary>
/// "Not mentioned" and "zero" are different requests, and both used to read as 0.
/// </summary>
public class PpmTargetUnsetTests
{
    [Fact]
    [Trait("Category", "Unit")]
    public void Parse_AnElementLeftOut_IsUnsetAndZeroIsNot()
    {
        PpmTarget target = new PpmTargetParser().Parse("N=150 s=0 L=100");

        target.Unset.Should().Contain("Ca").And.NotContain("N").And.NotContain("S").And.NotContain("L");
        target.Unset.Should().HaveCount(ElementGroups.All.Count - 2);
        target.Ca.Value.Should().Be(0);
        target.S.Value.Should().Be(0);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Build_AnElementNeverAdded_IsUnsetAndZeroIsNot()
    {
        PpmTarget target = new PpmTargetBuilder().AddN(150).AddS(0).AddLiters(10).Build();

        target.Unset.Should().BeEquivalentTo(ElementGroups.All.Except(["N", "S"]));
    }

    /// <summary>
    /// Deducting the water must not turn an element nobody asked about into a demand for none of it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void AdjustFor_KeepsWhatIsUnset()
    {
        PpmTarget target = new PpmTargetParser().Parse("N=150 Ca=50 S=0");

        PpmTarget adjusted = target.AdjustFor(new WaterProfileBuilder().AddCa(60).AddMg(5).Build()).Target;

        adjusted.Unset.Should().BeEquivalentTo(target.Unset);
        adjusted.Ca.Value.Should().Be(0);
    }
}
