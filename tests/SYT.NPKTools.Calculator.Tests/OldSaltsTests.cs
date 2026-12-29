using AwesomeAssertions;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Catalog;
using SYT.NPKTools.Fertilizers;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers what people had described before a fertilizer had a label: it is still in their browsers, files and links.
/// </summary>
public class OldSaltsTests
{
    /// <summary>What the version before this change stored in the browser and in a file, written by that version.</summary>
    internal const string Draft = """
        {
          "target": "N=150 P=50 K=210 Ca=160 Mg=50 Fe=1.4 Cu=0.05 Mn=0.55 Zn=0.33 B=0.33 Mo=0.05 L=100",
          "water": { "N": 0, "P": 0, "K": 0, "Ca": 0, "Mg": 0, "S": 0, "Fe": 0, "Cu": 0, "Mn": 0, "Zn": 0, "B": 0, "Mo": 0, "Cl": 0, "Si": 0, "Se": 0, "Na": 0 },
          "salts": [
            "boric-acid", "copper-sulfate", "magnesium-nitrate", "magnesium-sulfate", "manganese-sulfate",
            "monopotassium-phosphate", "sodium-molybdate", "zinc-sulfate", "Shop KNO3", "Calcinit", "Iron ~11%"
          ],
          "concentrateLiters": 1,
          "waterMode": "Osmosis",
          "waterPreset": "CalciumBicarbonateModerate",
          "waterEc": 0,
          "waterEcUnit": "MilliSiemensPerCm",
          "acidEnabled": false,
          "targetPh": 5.8,
          "waterPh": 7.6,
          "customSalts": [
            { "name": "Shop KNO3", "formula": "KNO3", "tank": 1, "percentages": {}, "solubility": 316 },
            { "name": "Calcinit", "tank": 1, "percentages": { "No3": 14.4, "Nh4": 1.1, "Ca": 19 } },
            { "name": "Iron ~11%", "tank": 2, "percentages": { "FeDtpa": 11 } },
            { "name": "Unused KCl", "formula": "KCl", "tank": 2, "percentages": {} }
          ]
        }
        """;

    /// <summary>The address that version had for the same setup.</summary>
    internal const string Link =
        "v=3&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20Fe%3D1.4%20Cu%3D0.05%20Mn%3D0.55%20Zn%3D0.33%20B%3D0.33"
        + "%20Mo%3D0.05%20L%3D100&s=boric-acid.copper-sulfate.magnesium-nitrate.magnesium-sulfate.manganese-sulfate"
        + ".monopotassium-phosphate.sodium-molybdate.zinc-sulfate&x=3&c=1&wm=Osmosis&wp=CalciumBicarbonateModerate&we=0"
        + "&wu=MilliSiemensPerCm&ap=5.8&aw=7.6&cs=Shop%20KNO3~KNO3~A~~316&cs=Calcinit~~A~Ca%3A19%3BNh4%3A1.1%3BNo3%3A14.4"
        + "&cs=Iron%20%257E11%25~~B~FeDtpa%3A11&cs=Unused%20KCl~KCl~B~&n=12";

    // The recipe that version gave for it, in grams for 100 L.
    private static readonly Dictionary<string, double> Recipe = new()
    {
        ["Boric Acid"] = 0.188755,
        ["Copper Sulfate Pentahydrate"] = 0.019646,
        ["Magnesium Sulfate Heptahydrate (MGS)"] = 50.704746,
        ["Manganese Sulfate Monohydrate"] = 0.1692,
        ["Potassium Dihydrogen Phosphate (MKP)"] = 23.891591,
        ["Sodium Molybdate Dihydrate"] = 0.012608,
        ["Zinc Sulfate Monohydrate"] = 0.090577,
        ["Shop KNO3"] = 31.795498,
        ["Calcinit"] = 76.832865,
        ["Iron ~11%"] = 1.272727,
    };

    private static void ShouldBeTheOldSetup(CalculatorModel page)
    {
        page.Own.Select(own => own.Name).Should().Equal("Shop KNO3", "Calcinit", "Iron ~11%", "Unused KCl");
        page.Selected.Should().NotContain("Unused KCl");

        FertilizerDefinition[] own = [.. page.Own];
        own[0].Formula.Should().Be("KNO3");
        own[0].SolubilityGPerL.Should().Be(316);
        own[0].Tank.Should().Be(ConcentrateType.A);
        own[1].Label.Should().BeEquivalentTo(
            [new LabelLine("N-NO3", LabelBasis.Element, 14.4), new("N-NH4", LabelBasis.Element, 1.1), new("Ca", LabelBasis.Element, 19)]);
        own[2].Label.Should().Equal(new LabelLine("Fe", LabelBasis.Element, 11, "DTPA"));
        own[2].Tank.Should().Be(ConcentrateType.B);

        page.Recalculate();
        Dictionary<string, double> grams = page.Recipes[0].Mix.ToDictionary(salt => salt.Name.Value, salt => salt.Weight.Value);
        grams.Keys.Should().BeEquivalentTo(Recipe.Keys);
        grams.Should().AllSatisfy(salt => salt.Value.Should().BeApproximately(Recipe[salt.Key], 1e-5, because: salt.Key));
    }

    /// <summary>
    /// The setup a browser or a file has from before opens with all of its bags, the ticks where they were, and weighs out
    /// to the gram what it did.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void FromJson_ForAnOldSetup_MovesTheSaltsAndKeepsTheRecipe()
    {
        CalculatorModel page = new();

        page.Apply(CalculatorState.FromJson(Draft)!).Should().BeTrue();

        ShouldBeTheOldSetup(page);
        page.Capture().ToJson().Should().NotContain("customSalts");
    }

    /// <summary>The same through the link of that time.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_ForAnOldLink_MovesTheSaltsAndKeepsTheRecipe()
    {
        CalculatorModel page = new();

        page.Open("#" + Link, saved: null).Should().BeTrue();

        ShouldBeTheOldSetup(page);
    }

    /// <summary>
    /// The first reload after the update has the old address and the old setup, each converted by itself. It is still the
    /// grower's own setup and not a link from somebody else.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Open_ForTheOldAddressOfTheOldSetup_IsNotASharedLink()
    {
        // The unticked bag is in the old address and would not be in a new one.
        CalculatorModel page = new();

        page.Open("#" + Link, CalculatorState.FromJson(Draft)).Should().BeTrue();

        page.IsSharedLink.Should().BeFalse();
        ShouldBeTheOldSetup(page);
    }

    /// <summary>
    /// The formula won when both were there, so it is the formula that the label comes from.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void FromJson_ForASaltWithBoth_TakesTheFormula()
    {
        FertilizerDefinition salt = Only("""{"name":"Both","formula":"KNO3","tank":1,"percentages":{"K":1}}""")!;

        salt.Label.Select(line => line.Nutrient).Should().Equal("N-NO3", "K");
        salt.Label[1].Percent.Should().BeApproximately(38.672, 0.02);
    }

    /// <summary>
    /// Every form there was has its place on a label, chelates included.
    /// </summary>
    [Theory]
    [InlineData("No3", "N-NO3", null)]
    [InlineData("Nh4", "N-NH4", null)]
    [InlineData("Nh2", "N-urea", null)]
    [InlineData("P", "P", null)]
    [InlineData("K", "K", null)]
    [InlineData("Ca", "Ca", null)]
    [InlineData("CaEdta", "Ca", "EDTA")]
    [InlineData("Mg", "Mg", null)]
    [InlineData("MgEdta", "Mg", "EDTA")]
    [InlineData("S", "S", null)]
    [InlineData("Fe", "Fe", null)]
    [InlineData("FeEdta", "Fe", "EDTA")]
    [InlineData("FeDtpa", "Fe", "DTPA")]
    [InlineData("FeEddha", "Fe", "EDDHA")]
    [InlineData("FeHbed", "Fe", "HBED")]
    [InlineData("Cu", "Cu", null)]
    [InlineData("CuEdta", "Cu", "EDTA")]
    [InlineData("Mn", "Mn", null)]
    [InlineData("MnEdta", "Mn", "EDTA")]
    [InlineData("Zn", "Zn", null)]
    [InlineData("ZnEdta", "Zn", "EDTA")]
    [InlineData("B", "B", null)]
    [InlineData("Mo", "Mo", null)]
    [InlineData("Cl", "Cl", null)]
    [InlineData("Si", "Si", null)]
    [InlineData("Se", "Se", null)]
    [InlineData("Na", "Na", null)]
    [Trait("Category", "Unit")]
    public void FromJson_ForEveryOldForm_PutsItOnTheLabel(string form, string nutrient, string? chelate)
    {
        FertilizerDefinition salt = Only($$$"""{"name":"Bag","tank":2,"percentages":{"{{{form}}}":3}}""")!;

        salt.Label.Should().Equal(new LabelLine(nutrient, LabelBasis.Element, 3, chelate));
    }

    /// <summary>
    /// What the old version refused or dropped is not a reason to lose the rest of the setup.
    /// </summary>
    /// <param name="salt">The entry in the file.</param>
    [Theory]
    [InlineData("""{"name":"Broken","formula":"Zz9","tank":1}""")]
    [InlineData("""{"name":"Pasted","formula":"KNO99999999999","tank":1}""")]
    [InlineData("""{"name":"Empty","tank":1,"percentages":{}}""")]
    [InlineData("""{"name":"Too much","tank":1,"percentages":{"K":70,"Ca":45}}""")]
    [InlineData("""{"name":"Odd","tank":1,"percentages":{"Unobtainium":5}}""")]
    [InlineData("""{"tank":1,"percentages":{"K":5}}""")]
    [InlineData("""{"name":"No figures","tank":1,"percentages":null}""")]
    [InlineData("null")]
    [Trait("Category", "Unit")]
    public void FromJson_ForAnUnusableSalt_LeavesOnlyThatOut(string salt)
    {
        CalculatorState? state = CalculatorState.FromJson(
            $$"""{"target":"N=150 L=50","customSalts":[{{salt}},{"name":"Good","formula":"KNO3","tank":1}]}""");

        state!.Fertilizers.Should().ContainSingle().Which.Name.Should().Be("Good");
        CalculatorModel page = new();
        page.Apply(state);
        page.Liters.Should().Be(50);
    }

    /// <summary>
    /// An old salt with the name of a built-in one was the one its tick meant, and still is.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void FromJson_ForASaltNamedLikeABuiltInOne_TicksTheRightOne()
    {
        CalculatorModel page = new();
        page.Apply(CalculatorState.FromJson(
            """{"target":"N=150 L=50","salts":["Potassium Nitrate"],"customSalts":[{"name":"Potassium Nitrate","formula":"KCl","tank":1}]}""")!);

        page.Selected.Should().Equal("Potassium Nitrate (2)");
    }

    private static FertilizerDefinition? Only(string salt) =>
        CalculatorState.FromJson($$"""{"target":"N=150 L=50","customSalts":[{{salt}}]}""")!.Fertilizers.SingleOrDefault();
}
