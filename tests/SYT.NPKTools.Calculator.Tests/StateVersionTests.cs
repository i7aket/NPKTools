using AwesomeAssertions;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Fertilizers;
using SYT.NPKTools.Nutrients;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers carrying the new settings between sessions, and the old ones still arriving.
/// </summary>
/// <remarks>
/// A link someone saved is a promise. Version 1 links carry no water mode, so one has to be inferred,
/// and the only honest inference is what the link's own numbers say: water values mean an analysis,
/// no water values mean reverse osmosis.
/// </remarks>
public class StateVersionTests
{
    /// <summary>
    /// Ten links the earlier versions wrote — three by version 1, seven by version 2 — and the formulas of the
    /// salts those versions had ticked in them.
    /// </summary>
    /// <remarks>
    /// Produced by running the old code, not by hand. Formulas rather than names, because a name is wording
    /// that may be improved and the promise is about the salt.
    /// </remarks>
    public static TheoryData<string, string> OldLinks => new()
    {
        {
            "v=1&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20S%3D65%20L%3D100&n=34&c=1",
            "NH₄Cl NH₄NO₃ (NH₄)2SO₄ H₃BO₃ CaCl₂*6H₂O Ca(H₂PO₄)2*H₂O Ca(NO₃)2*4H₂O Cu(NO₃)2*6H₂O CuSO₄*5H₂O"
            + " C₁₀H₁₂CuN₂Na₂O₈*2H₂O C₁₀H₁₂N₂O₈NaFe*3H₂O C₁₀H₁₂N₂O₈Na₂Mn*2H₂O C₁₀H₁₂N₂O₈Na₂Zn*2H₂O FeSO₄*7H₂O"
            + " Fe(NO₃)3*9H₂O Mg(NO₃)2*6H₂O MgSO₄*7H₂O Mn(NO₃)2 MnSO₄*H₂O NH₄H₂PO₄ H₃PO₄ KCl K₂HPO₄ KH₂PO₄ KNO₃"
            + " K₂SO₄ Na₂B₄O₇*10H₂O Na₂MoO₄*2H₂O Na2SeO4 Na₂SiO₃ CO(NH₂)2 CO(NH₂)2*H₃PO₄ Zn(NO₃)2*6H₂O ZnSO₄*H₂O"
        },
        {
            "v=1&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20S%3D65%20L%3D100&w=Ca%3A40&n=34&x=0.21.30"
            + "&c=1",
            "NH₄NO₃ (NH₄)2SO₄ H₃BO₃ CaCl₂*6H₂O Ca(H₂PO₄)2*H₂O Ca(NO₃)2*4H₂O Cu(NO₃)2*6H₂O CuSO₄*5H₂O"
            + " C₁₀H₁₂CuN₂Na₂O₈*2H₂O C₁₀H₁₂N₂O₈NaFe*3H₂O C₁₀H₁₂N₂O₈Na₂Mn*2H₂O C₁₀H₁₂N₂O₈Na₂Zn*2H₂O FeSO₄*7H₂O"
            + " Fe(NO₃)3*9H₂O Mg(NO₃)2*6H₂O MgSO₄*7H₂O Mn(NO₃)2 MnSO₄*H₂O NH₄H₂PO₄ H₃PO₄ K₂HPO₄ KH₂PO₄ KNO₃ K₂SO₄"
            + " Na₂B₄O₇*10H₂O Na₂MoO₄*2H₂O Na2SeO4 Na₂SiO₃ CO(NH₂)2*H₃PO₄ Zn(NO₃)2*6H₂O ZnSO₄*H₂O"
        },
        {
            "v=1&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20S%3D65%20L%3D100&n=34&x=0.1.2.3.4.5.7.8.9"
            + ".10.11.12.13.14.15.17.18.19.20.21.22.25.26.27.28.29.30.31.32.33&c=1",
            "Ca(NO₃)2*4H₂O MgSO₄*7H₂O KH₂PO₄ KNO₃"
        },
        {
            "v=2&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20L%3D100&n=34&x=0.1.2.4.5.7.9.11.12.13.14.17"
            + ".19.20.21.22.26.28.29.30.31.32&c=1&wm=Osmosis&wp=CalciumBicarbonateModerate&we=0"
            + "&wu=MilliSiemensPerCm&ap=5.8&aw=7.6",
            "H₃BO₃ Ca(NO₃)2*4H₂O CuSO₄*5H₂O C₁₀H₁₂N₂O₈NaFe*3H₂O Mg(NO₃)2*6H₂O MgSO₄*7H₂O MnSO₄*H₂O KH₂PO₄ KNO₃"
            + " K₂SO₄ Na₂MoO₄*2H₂O ZnSO₄*H₂O"
        },
        {
            "v=2&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20L%3D100&n=34&x=0.1.2.3.4.5.6.7.8.9.10.11.12"
            + ".13.14.15.16.17.18.19.20.21.22.23.24.25.26.27.28.29.30.31.32.33&c=1&wm=Osmosis"
            + "&wp=CalciumBicarbonateModerate&we=0&wu=MilliSiemensPerCm&ap=5.8&aw=7.6",
            ""
        },
        {
            "v=2&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20L%3D100&n=34&c=1&wm=Osmosis"
            + "&wp=CalciumBicarbonateModerate&we=0&wu=MilliSiemensPerCm&ap=5.8&aw=7.6",
            "NH₄Cl NH₄NO₃ (NH₄)2SO₄ H₃BO₃ CaCl₂*6H₂O Ca(H₂PO₄)2*H₂O Ca(NO₃)2*4H₂O Cu(NO₃)2*6H₂O CuSO₄*5H₂O"
            + " C₁₀H₁₂CuN₂Na₂O₈*2H₂O C₁₀H₁₂N₂O₈NaFe*3H₂O C₁₀H₁₂N₂O₈Na₂Mn*2H₂O C₁₀H₁₂N₂O₈Na₂Zn*2H₂O FeSO₄*7H₂O"
            + " Fe(NO₃)3*9H₂O Mg(NO₃)2*6H₂O MgSO₄*7H₂O Mn(NO₃)2 MnSO₄*H₂O NH₄H₂PO₄ H₃PO₄ KCl K₂HPO₄ KH₂PO₄ KNO₃"
            + " K₂SO₄ Na₂B₄O₇*10H₂O Na₂MoO₄*2H₂O Na2SeO4 Na₂SiO₃ CO(NH₂)2 CO(NH₂)2*H₃PO₄ Zn(NO₃)2*6H₂O ZnSO₄*H₂O"
        },
        {
            "v=2&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20L%3D100&n=34&x=0.1.2.3.4.5.7.8.9.10.11.12"
            + ".13.14.15.17.18.19.21.22.23.25.26.27.28.29.30.31.32&c=1&wm=Osmosis&wp=CalciumBicarbonateModerate"
            + "&we=0&wu=MilliSiemensPerCm&ap=5.8&aw=7.6",
            "Ca(NO₃)2*4H₂O MgSO₄*7H₂O H₃PO₄ KNO₃ ZnSO₄*H₂O"
        },
        {
            "v=2&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20L%3D100&w=Ca%3A45&n=34&x=1.3.5.7.9.11.13.15"
            + ".17.19.21.23.25.27.29.31.33&c=1&wm=Analysis&wp=CalciumBicarbonateModerate&we=0&wu=MilliSiemensPerCm"
            + "&ae=1&ay=Phosphoric85&ap=5.8&aw=7.6",
            "NH₄Cl (NH₄)2SO₄ CaCl₂*6H₂O Ca(NO₃)2*4H₂O CuSO₄*5H₂O C₁₀H₁₂N₂O₈NaFe*3H₂O C₁₀H₁₂N₂O₈Na₂Zn*2H₂O"
            + " Fe(NO₃)3*9H₂O MgSO₄*7H₂O MnSO₄*H₂O H₃PO₄ K₂HPO₄ KNO₃ Na₂B₄O₇*10H₂O Na2SeO4 CO(NH₂)2 Zn(NO₃)2*6H₂O"
        },
        {
            "v=2&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20L%3D100&n=34&x=0.2.4.6.8.10.12.14.16.18.20"
            + ".22.24.26.28.30.32&c=1&wm=Osmosis&wp=CalciumBicarbonateModerate&we=0&wu=MilliSiemensPerCm&ap=5.8"
            + "&aw=7.6",
            "NH₄NO₃ H₃BO₃ Ca(H₂PO₄)2*H₂O Cu(NO₃)2*6H₂O C₁₀H₁₂CuN₂Na₂O₈*2H₂O C₁₀H₁₂N₂O₈Na₂Mn*2H₂O FeSO₄*7H₂O"
            + " Mg(NO₃)2*6H₂O Mn(NO₃)2 NH₄H₂PO₄ KCl KH₂PO₄ K₂SO₄ Na₂MoO₄*2H₂O Na₂SiO₃ CO(NH₂)2*H₃PO₄ ZnSO₄*H₂O"
        },
        {
            "v=2&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20L%3D100&n=36&x=0.1.2.4.5.6.7.9.11.12.13.14"
            + ".17.19.20.21.22.26.28.29.30.31.32.35&c=1&wm=Osmosis&wp=CalciumBicarbonateModerate&we=0"
            + "&wu=MilliSiemensPerCm&ap=5.8&aw=7.6&cs=Calcinit~~A~Ca%3A19%3BNh4%3A1.1%3BNo3%3A14.4"
            + "&cs=Shop%20KCl~KCl~A~",
            "H₃BO₃ own:Calcinit CuSO₄*5H₂O C₁₀H₁₂N₂O₈NaFe*3H₂O Mg(NO₃)2*6H₂O MgSO₄*7H₂O MnSO₄*H₂O KH₂PO₄ KNO₃"
            + " K₂SO₄ Na₂MoO₄*2H₂O ZnSO₄*H₂O"
        },
    };

    /// <summary>
    /// An old link opens with the salts it was sent with, whatever has joined the catalogue since.
    /// </summary>
    /// <param name="link">The link.</param>
    /// <param name="formulas">What was ticked in it. A salt of the sender's own is written own:name.</param>
    [Theory]
    [MemberData(nameof(OldLinks))]
    [Trait("Category", "Unit")]
    public void Open_ForAnOldLink_TicksTheSameSalts(string link, string formulas)
    {
        CalculatorModel page = new();

        page.Open("#" + link, saved: null).Should().BeTrue();

        Fertilizer[] ticked = [.. page.Catalogue.Where(f => page.Selected.Contains(f.Name.Value))];
        ticked.Select(f => f.CatalogueId is null ? $"own:{f.Name.Value.Replace(' ', '_')}" : f.Formula.Value)
            .Should().BeEquivalentTo(formulas.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        // Three strengths of phosphoric acid share a formula, and the bag of calcium nitrate is nearly the salt.
        ticked.Select(f => f.CatalogueId).Should().NotContain(
            ["calcium-nitrate-greenhouse", "phosphoric-acid-75", "phosphoric-acid-85", "iron-dtpa", "iron-eddha"]);

        // And the link the page writes from it says the same again.
        CalculatorModel again = new();
        again.Open(page.Capture().ToFragment(), saved: null).Should().BeTrue();
        again.Selected.Should().BeEquivalentTo(page.Selected);
    }

    /// <summary>
    /// A file and this browser's own memory named the salts, and two of those names have changed since.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Apply_ForAFileWithTheOldNames_TicksTheSameSalts()
    {
        CalculatorState? file = CalculatorState.FromJson(
            """{"target":"N=150 L=50","salts":["Calcium Nitrate Tetrahydrate","Phosphoric Acid","EDTA Fe13%"]}""");

        CalculatorModel page = new();
        page.Apply(file!);

        page.Capture().Salts.Should().BeEquivalentTo("calcium-nitrate-pure", "phosphoric-acid-100", "iron-edta");
    }

    /// <summary>
    /// The frozen list keeps its length, and every salt in it is still on offer.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void LegacyCatalogue_StillPointsAtSaltsOnOffer()
    {
        LegacyCatalogue.Salts.Should().HaveCount(34);
        new CalculatorModel().Catalogue.Select(f => f.CatalogueId)
            .Should().Contain(LegacyCatalogue.Salts.Select(salt => salt.Id));
    }

    /// <summary>
    /// A new link names its salts by id, so nothing about the catalogue's size or order is in it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ToFragment_NamesTheSaltsById()
    {
        CalculatorModel page = new();
        page.Selected.Clear();
        page.Selected.UnionWith(["Potassium Nitrate", "DTPA Fe11.6%"]);

        page.Capture().ToFragment().Should().StartWith("v=3&").And.Contain("&s=iron-dtpa.potassium-nitrate&")
            .And.EndWith("&n=2");
    }

    /// <summary>
    /// A link cut off in a chat window is reported wherever the cut fell. Part of a shelf passed off as the whole
    /// one is another recipe: "urea-phosphate" cut short is urea, and a bag that lost its nitrogen on the way is
    /// topped up from the other salts.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_ForALinkCutShort_AlwaysSaysSo()
    {
        CalculatorModel sender = new() { AcidEnabled = true };
        sender.Selected.UnionWith(["Urea Phosphate (UP)"]);
        sender.TryAddCustomSalt(new CustomSalt { Name = "Shop KCl", Formula = "KCl" }, out _).Should().BeTrue();
        sender.Selected.Remove("Shop KCl");
        CustomSalt bag = new()
        {
            Name = "My bag",
            Percentages = { ["Ca"] = 19, ["Nh4"] = 1.1, ["No3"] = 14.4 },
        };
        sender.TryAddCustomSalt(bag, out _).Should().BeTrue();
        string link = sender.Capture().ToFragment();

        for (int length = "v=3".Length; length < link.Length; length++)
        {
            new CalculatorModel().Open(link[..length], saved: null).Should().BeFalse(because: link[..length]);
        }

        CalculatorModel page = new();
        page.Open(link, saved: null).Should().BeTrue();
        page.Capture().Should().BeEquivalentTo(sender.Capture());
    }

    /// <summary>
    /// An id nobody knows is reported, and the salts beside it are still ticked.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_ForAnUnknownId_TicksTheRestAndSaysSo()
    {
        CalculatorModel page = new();

        page.Open("v=3&t=N%3D150%20L%3D50&s=potassium-nitrate.moon-dust&n=2", saved: null).Should().BeFalse();

        page.Capture().Salts.Should().Equal("potassium-nitrate");
    }

    /// <summary>
    /// Somebody described the bag before the catalogue had it, under the name it has now. Their composition is
    /// kept beside ours, ticked or not as they left it, instead of ours taking its place unseen.
    /// </summary>
    /// <param name="ticked">Whether they had it ticked.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Category", "Unit")]
    public void Open_ForAnOwnSaltWhoseNameTheCatalogueTook_KeepsBoth(bool ticked)
    {
        CalculatorModel page = new();
        page.Open(
            "v=2&t=N%3D150%20L%3D50&n=35&x=" + (ticked ? "0" : "0.34") + "&cs=DTPA%20Fe11.6%25~~A~FeDtpa%3A7",
            saved: null).Should().BeTrue();

        page.CustomSalts.Should().ContainSingle().Which.Percentages["FeDtpa"].Should().Be(7);
        page.Selected.Should().NotContain("DTPA Fe11.6%");
        page.Selected.Contains("DTPA Fe11.6% (2)").Should().Be(ticked);

        CalculatorModel reloaded = new();
        reloaded.Open(page.Capture().ToFragment(), CalculatorState.FromJson(page.Capture().ToJson()));
        reloaded.Selected.Should().BeEquivalentTo(page.Selected);
        reloaded.IsSharedLink.Should().BeFalse();
    }

    /// <summary>
    /// A shelf holds ids and own names side by side, so an id is not a name anybody can give.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryAddCustomSalt_NamedLikeAnId_IsRefused()
    {
        CalculatorModel page = new();

        page.TryAddCustomSalt(new CustomSalt { Name = "Potassium-Nitrate", Formula = "KCl" }, out SaltProblem? problem)
            .Should().BeFalse();

        problem!.Key.Should().Be("salt.error.duplicateName");
    }

    /// <summary>
    /// Everything entered survives a trip through a file.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Capture_ThenApply_RoundTripsTheWaterAndAcidSettings()
    {
        CalculatorModel written = new()
        {
            Mode = WaterInputMode.ConductivityWithTests,
            WaterPresetId = WaterPreset.SodiumExchangeSoftened.Id,
            WaterEc = 320,
            WaterEcUnit = EcUnit.Ppm500,
            WaterGh = 1.5,
            WaterKh = 9,
            AcidEnabled = true,
            AcidId = Acid.Phosphoric85.Id,
            WaterPh = 7.9,
            TargetPh = 6.1,
        };

        CalculatorModel read = new();
        read.Apply(CalculatorState.FromJson(written.Capture().ToJson())!);

        read.Mode.Should().Be(WaterInputMode.ConductivityWithTests);
        read.WaterPresetId.Should().Be(WaterPreset.SodiumExchangeSoftened.Id);
        read.WaterEc.Should().Be(320);
        read.WaterEcUnit.Should().Be(EcUnit.Ppm500);
        read.WaterGh.Should().Be(1.5);
        read.WaterKh.Should().Be(9);
        read.AcidEnabled.Should().BeTrue();
        read.AcidId.Should().Be(Acid.Phosphoric85.Id);
        read.WaterPh.Should().Be(7.9);
        read.TargetPh.Should().Be(6.1);
    }

    /// <summary>
    /// And through a link.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ToFragment_RoundTripsTheWaterSettings()
    {
        CalculatorModel written = new()
        {
            Mode = WaterInputMode.Conductivity,
            WaterPresetId = WaterPreset.CalciumBicarbonateHard.Id,
            WaterEc = 0.82,
            WaterEcUnit = EcUnit.MilliSiemensPerCm,
        };

        string fragment = written.Capture().ToFragment();
        (CalculatorState? carried, _) = CalculatorState.FromFragment(fragment);
        CalculatorModel read = new();
        read.Apply(carried!);

        read.Mode.Should().Be(WaterInputMode.Conductivity);
        read.WaterPresetId.Should().Be(WaterPreset.CalciumBicarbonateHard.Id);
        read.WaterEc.Should().BeApproximately(0.82, 1e-9);
    }

    /// <summary>
    /// A version 1 link with water values means someone typed an analysis in.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Apply_ForAVersionOneStateWithWater_InfersAnalysisMode()
    {
        CalculatorState state = new()
        {
            Target = "N=150 L=100",
            Water = new Dictionary<string, double> { ["Ca"] = 40 },
        };

        CalculatorModel read = new();
        read.Apply(state);

        read.Mode.Should().Be(WaterInputMode.Analysis);
        read.Water["Ca"].Should().Be(40);
    }

    /// <summary>
    /// A version 1 link with no water values means reverse osmosis, which is what it always meant.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Apply_ForAVersionOneStateWithoutWater_InfersOsmosis()
    {
        CalculatorState state = new() { Target = "N=150 L=100" };

        CalculatorModel read = new();
        read.Apply(state);

        read.Mode.Should().Be(WaterInputMode.Osmosis);
        read.AcidEnabled.Should().BeFalse();
    }

    /// <summary>
    /// An old link still opens: the salts and the target arrive as they always did.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void FromFragment_ReadsAVersionOneFragment()
    {
        (CalculatorState? read, _) = CalculatorState.FromFragment("v=1&t=N%3D150%20L%3D50");

        read.Should().NotBeNull();
        read!.Target.Should().Be("N=150 L=50");
    }

    /// <summary>
    /// An unknown preset in a stale file is dropped rather than accepted, the same way an unknown salt
    /// name is.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Apply_ForAnUnknownPreset_KeepsTheDefault()
    {
        CalculatorState state = new() { WaterPresetId = "SeaWaterFromMars" };

        CalculatorModel read = new();
        read.Apply(state);

        read.WaterPresetId.Should().Be(WaterPreset.CalciumBicarbonateModerate.Id);
    }
}
