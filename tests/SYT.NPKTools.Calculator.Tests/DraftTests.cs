using AwesomeAssertions;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Nutrients;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers what a grower finds after a reload, and whose setup it is after opening a link.
/// </summary>
/// <remarks>
/// The address and local storage both carry the setup, and a reload reads both. These tests go through
/// the same door the page does — the fragment and the stored JSON — because each half used to work on
/// its own while the pair lost the shelf.
/// </remarks>
public class DraftTests
{
    private static string Link(CalculatorModel model) => model.Capture().ToFragment();

    private static CalculatorState Stored(CalculatorModel model) =>
        CalculatorState.FromJson(model.Capture().ToJson())!;

    private static CalculatorModel Edited()
    {
        CalculatorModel model = new();
        model.TryAddCustomSalt(
            new CustomSalt { Name = "Shop KNO3", Formula = "KNO3", SolubilityGramsPerLitre = 316 },
            out _).Should().BeTrue();

        foreach (string name in model.BuiltInNames.Where(model.Selected.Contains).Take(3))
        {
            model.Selected.Remove(name).Should().BeTrue();
        }

        return model;
    }

    /// <summary>
    /// A salt of one's own and three unticked ones come back from a reload exactly as they were.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_AfterAReload_RestoresTheShelf()
    {
        CalculatorModel before = Edited();

        CalculatorModel after = new();
        after.Open("#" + Link(before), Stored(before)).Should().BeTrue();

        after.Selected.Should().BeEquivalentTo(before.Selected);
        after.CustomSalts.Should().BeEquivalentTo(before.CustomSalts);
        after.IsSharedLink.Should().BeFalse("it is the grower's own setup, whichever copy it came from");
    }

    /// <summary>
    /// The same on somebody else's browser, where there is only the link.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_ForALinkWithACustomSalt_RestoresTheShelfWithoutLocalStorage()
    {
        CalculatorModel before = Edited();

        CalculatorModel after = new();
        after.Open(Link(before), saved: null).Should().BeTrue();

        after.Selected.Should().BeEquivalentTo(before.Selected);
        after.CustomSalts.Should().BeEquivalentTo(before.CustomSalts);
    }

    /// <summary>
    /// A link pasted into a tab that already has a custom salt of its own still means the sender's salts, not
    /// whatever this tab happens to have added to them.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_InATabWithItsOwnCustomSalt_StillReadsTheSendersShelf()
    {
        CalculatorModel sender = new();
        sender.Selected.Remove(sender.BuiltInNames[0]);

        CalculatorModel receiver = Edited();
        receiver.Open(Link(sender), saved: null).Should().BeTrue();

        receiver.Selected.Should().BeEquivalentTo(sender.Selected);
        receiver.CustomSalts.Should().BeEmpty();
    }

    /// <summary>
    /// An empty shelf is a choice, not a missing one: "None" followed by a reload must not tick
    /// everything again.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_ForAnEmptyShelf_RestoresItEmpty()
    {
        CalculatorModel before = new();
        before.Selected.Clear();

        CalculatorModel fromLink = new();
        fromLink.Open(Link(before), saved: null);
        CalculatorModel fromFile = new();
        fromFile.Apply(Stored(before));

        fromLink.Selected.Should().BeEmpty();
        fromFile.Selected.Should().BeEmpty();
    }

    /// <summary>
    /// A file that says nothing about salts is not a file with an empty shelf.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Apply_ForAFileWithoutSalts_LeavesTheShelfAlone()
    {
        CalculatorModel model = Edited();
        string[] before = [.. model.Selected.Except(["Shop KNO3"])];

        model.Apply(CalculatorState.FromJson("""{"target":"N=150 L=50"}""")!);

        model.Selected.Should().BeEquivalentTo(before);
    }

    /// <summary>
    /// Somebody else's link shows their setup and says that it is theirs, which is what keeps the page
    /// from saving it over the grower's own.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_ForALinkThatDiffersFromTheDraft_ReportsItAsShared()
    {
        CalculatorModel mine = Edited();
        CalculatorModel theirs = new() { Liters = 42 };

        CalculatorModel page = new();
        page.Open(Link(theirs), Stored(mine));

        page.Liters.Should().Be(42);
        page.IsSharedLink.Should().BeTrue();

        // The bare address brings the grower's own back.
        page.Open(fragment: null, Stored(mine));

        page.Selected.Should().BeEquivalentTo(mine.Selected);
        page.IsSharedLink.Should().BeFalse();
    }

    /// <summary>
    /// With nothing saved here there is nothing to protect, so a first visit through a link is
    /// remembered like any other.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_WithoutADraft_IsNotShared()
    {
        CalculatorModel page = new();

        page.Open(Link(new CalculatorModel { Liters = 42 }), saved: null);

        page.Liters.Should().Be(42);
        page.IsSharedLink.Should().BeFalse();
    }

    /// <summary>
    /// A cleared reservoir is reported, with the acid switched on as well as off — the acid dose needs
    /// a volume and used to throw without one.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Category", "Unit")]
    public void Recalculate_WithoutAVolume_AsksForOne(bool acid)
    {
        CalculatorModel model = new()
        {
            Mode = WaterInputMode.Conductivity,
            WaterPresetId = WaterPreset.CalciumBicarbonateHard.Id,
            AcidEnabled = acid,
            Liters = 0,
        };
        model.SeedReadingFromPreset();

        model.Invoking(m => m.Recalculate()).Should().NotThrow();

        model.ErrorKey.Should().Be("error.target.litres");
        model.Recipes.Should().BeEmpty();
        model.Alkalinity.Should().BeGreaterThan(0, "the water card does not depend on the volume");
    }

    /// <summary>
    /// And a reload in that state keeps the target. The parser refuses a volume of zero, which used to
    /// throw away every other number in the same string.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_AfterAReloadWithoutAVolume_KeepsTheTarget()
    {
        CalculatorModel before = new() { Liters = 0 };
        before.TargetFields["N"] = 123;

        CalculatorModel after = new();
        after.Open(Link(before), Stored(before));

        after.TargetFields["N"].Should().Be(123);
        after.Liters.Should().Be(0);
    }

    /// <summary>
    /// A chlorine target of zero, typed in capitals, ends in the same three characters and is not a
    /// cleared reservoir.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TargetText_EndingInZeroChlorine_IsNotAClearedVolume()
    {
        CalculatorModel model = new() { TargetText = "N=150 L=50 CL=0" };

        model.Liters.Should().Be(50);
    }

    /// <summary>
    /// A tilde separates the fields of a salt in a link, so one in the name has to be escaped.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_ForASaltNamedWithTheSeparator_KeepsIt()
    {
        CalculatorModel before = new();
        before.TryAddCustomSalt(new CustomSalt { Name = "KNO3 ~13%", Formula = "KNO3" }, out _)
            .Should().BeTrue();

        CalculatorModel after = new();
        after.Open(Link(before), saved: null);

        after.CustomSalts.Should().ContainSingle().Which.Name.Should().Be("KNO3 ~13%");
        after.Selected.Should().Contain("KNO3 ~13%");
    }

    /// <summary>
    /// A stray space around a name does not separate a salt from its own tick.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_ForASaltNamedWithASpaceAtTheEnd_KeepsItTicked()
    {
        CalculatorModel before = new();
        before.TryAddCustomSalt(new CustomSalt { Name = "Shop KNO3 ", Formula = "KNO3" }, out _)
            .Should().BeTrue();

        CalculatorModel after = new();
        after.Open(Link(before), saved: null);

        after.Selected.Should().Contain("Shop KNO3");
    }

    /// <summary>
    /// Links already in the wild. Both were written by the version before this change.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_ForALinkWrittenBeforeThisChange_ReadsTheShelf()
    {
        CalculatorModel plain = new();
        plain.Open(
            "#v=2&t=N%3D150%20L%3D50"
            + "&n=34&x=0.33&c=1&wm=Osmosis&wp=CalciumBicarbonateModerate&we=0&wu=MilliSiemensPerCm&ay=Nitric60&ap=5.8&aw=7.6",
            saved: null).Should().BeTrue();
        string[] old = [.. LegacyCatalogue.Salts.Select(salt => salt.Id)];
        plain.Capture().Salts.Should().BeEquivalentTo(old.Skip(1).Take(32));

        // Position 34 is the first custom salt, unticked here; the second stays ticked.
        CalculatorModel custom = new();
        custom.Open(
            "#v=2&t=N%3D150%20L%3D50"
            + "&n=36&x=0.34&c=1&wm=Osmosis&wp=CalciumBicarbonateModerate&we=0&wu=MilliSiemensPerCm&ay=Nitric60&ap=5.8&aw=7.6&cs=One~KNO3~A~&cs=Two~KCl~A~",
            saved: null).Should().BeTrue();
        custom.Capture().Salts.Should().BeEquivalentTo([.. old.Skip(1), "Two"]);
    }

    /// <summary>
    /// A link whose count matches no catalogue there ever was says nothing about which salts it meant. The
    /// usual ones stay ticked, urea does not come along, the sender's own salts do, and the page says so.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_ForALinkWithAnImpossibleCount_KeepsTheUsualShelfAndSaysSo()
    {
        CalculatorModel model = new();

        model.Open("#v=2&t=N%3D150%20L%3D50&n=30&x=0&cs=One~KNO3~A~", saved: null).Should().BeFalse();

        model.Selected.Should().BeEquivalentTo([.. new CalculatorModel().Selected, "One"]);
    }

    /// <summary>
    /// A number no double can hold is left out. Read as infinity it got as far as the save, which throws,
    /// so a link could stop the page.
    /// </summary>
    [Theory]
    [InlineData("cs=One%7EKNO3%7EA%7E%7E1e999")]
    [InlineData("w=Ca:1e999")]
    [InlineData("c=1e999")]
    [Trait("Category", "Unit")]
    public void Open_ForALinkWithAnInfiniteNumber_CanStillBeSaved(string part)
    {
        CalculatorModel model = new();
        model.Open("#v=2&t=K%3D200%20L%3D100&" + part, null);

        model.Invoking(m => m.Capture().ToJson()).Should().NotThrow();
    }
}
