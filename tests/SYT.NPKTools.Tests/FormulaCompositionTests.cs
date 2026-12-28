using AwesomeAssertions;
using SYT.NPKTools.Fertilizers;
using Xunit;

namespace SYT.NPKTools.Tests;

/// <summary>
/// Covers turning a formula into a fertilizer the optimizer can use.
/// </summary>
public class FormulaCompositionTests
{
    /// <summary>
    /// The result is an ordinary fertilizer, indistinguishable from a catalogue one.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryCreate_FromAFormula_BuildsAUsableFertilizer()
    {
        bool created = FormulaComposition.TryCreate(
            "My potassium nitrate", "KNO3", ConcentrateType.A,
            out Fertilizer? salt, out FormulaProblem? problem);

        created.Should().BeTrue(because: problem?.ToString());
        salt!.Name.Value.Should().Be("My potassium nitrate");
        salt.Formula.Value.Should().Be("KNO3");
        salt.Potassium.Value.Should().BeApproximately(38.672, 0.02);
        salt.Nitrogen.Value.Should().BeApproximately(13.854, 0.02);
        salt.Type.Should().Be(ConcentrateType.A);
    }

    /// <summary>
    /// A micronutrient salt is recognised as micro by the same call the bundle generator uses, so it
    /// joins the micro bundles without anyone setting a flag.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryCreate_ForAMicronutrientSalt_IsClassifiedAsMicro()
    {
        FormulaComposition.TryCreate("My zinc sulfate", "ZnSO4*7H2O", ConcentrateType.B,
            out Fertilizer? zinc, out _).Should().BeTrue();
        FormulaComposition.TryCreate("My potassium nitrate", "KNO3", ConcentrateType.A,
            out Fertilizer? potassium, out _).Should().BeTrue();

        FertilizerBundleGenerator.IsMicro(zinc!).Should().BeTrue();
        FertilizerBundleGenerator.IsMicro(potassium!).Should().BeFalse();
    }

    /// <summary>
    /// Nitrogen keeps its forms, because the ion balance and the acid-base reading depend on them.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryCreate_KeepsTheNitrogenForms()
    {
        FormulaComposition.TryCreate("My ammonium nitrate", "NH4NO3", ConcentrateType.B,
            out Fertilizer? salt, out _).Should().BeTrue();

        salt!.Nitrogen.Nitrate.Should().BeApproximately(17.499, 0.02);
        salt.Nitrogen.Ammonium.Should().BeApproximately(17.499, 0.02);
    }

    /// <summary>The permanent id of every salt in the catalogue.</summary>
    public static TheoryData<string> CatalogueIds =>
        [.. new FertilizerCollectionBuilder().All().Build().Select(salt => salt.CatalogueId!)];

    /// <summary>
    /// The catalogue and the formula beside it agree both ways: every element of the formula is recorded, and
    /// nothing is recorded that the formula does not hold. Sodium was missing from the EDTA chelates, and a test
    /// that only checked what was recorded could not see it.
    /// </summary>
    /// <param name="id">The salt.</param>
    [Theory]
    [MemberData(nameof(CatalogueIds))]
    [Trait("Category", "Unit")]
    public void Catalogue_RecordsEveryElementOfTheFormulaAndNoOther(string id)
    {
        Fertilizer salt = new FertilizerCollectionBuilder().All().Build().Single(f => f.CatalogueId == id);

        if (id is "iron-dtpa" or "iron-eddha")
        {
            // Commercial mixtures of isomers and by-products: the label is the composition, there is no formula.
            salt.Iron.Value.Should().BeGreaterThan(0);
            ChemicalFormula.TryParse(salt.Formula.Value, out _, out _).Should().BeFalse();
            return;
        }

        ChemicalFormula.TryParse(salt.Formula.Value, out ChemicalFormula? formula, out _).Should().BeTrue();
        double strength = id switch { "phosphoric-acid-75" => 0.75, "phosphoric-acid-85" => 0.85, _ => 1 };

        // The bag's label is not the ideal double salt, and the label is what is weighed out.
        double tolerance = id == "calcium-nitrate-greenhouse" ? 0.5 : 0.02;

        // A ligand's nitrogen holds the metal and feeds nobody, so a chelate declares none.
        bool chelate = FormulaComposition.LooksChelated(formula!);
        (string Element, double Recorded, double InFormula)[] elements =
        [
            ("nitrate N", salt.Nitrogen.Nitrate, chelate ? 0 : formula!.NitratePercent),
            ("ammonium N", salt.Nitrogen.Ammonium, chelate ? 0 : formula!.AmmoniumPercent),
            ("amide N", salt.Nitrogen.Amine, chelate ? 0 : formula!.AmidePercent),
            ("all N", salt.Nitrogen.Value, chelate ? 0 : formula!.PercentOf("N")),
            ("P", salt.Phosphorus.Value, formula!.PercentOf("P")),
            ("K", salt.Potassium.Value, formula.PercentOf("K")),
            ("Ca", salt.Calcium.Value, formula.PercentOf("Ca")),
            ("Mg", salt.Magnesium.Value, formula.PercentOf("Mg")),
            ("S", salt.Sulfur.Value, formula.PercentOf("S")),
            ("Fe", salt.Iron.Value, formula.PercentOf("Fe")),
            ("Cu", salt.Copper.Value, formula.PercentOf("Cu")),
            ("Mn", salt.Manganese.Value, formula.PercentOf("Mn")),
            ("Zn", salt.Zinc.Value, formula.PercentOf("Zn")),
            ("B", salt.Boron.Value, formula.PercentOf("B")),
            ("Mo", salt.Molybdenum.Value, formula.PercentOf("Mo")),
            ("Cl", salt.Chlorine.Value, formula.PercentOf("Cl")),
            ("Si", salt.Silicon.Value, formula.PercentOf("Si")),
            ("Se", salt.Selenium.Value, formula.PercentOf("Se")),
            ("Na", salt.Sodium.Value, formula.PercentOf("Na")),
        ];

        foreach ((string element, double recorded, double inFormula) in elements)
        {
            recorded.Should().BeApproximately(inFormula * strength, tolerance, because: $"{salt.Name.Value}: {element}");
        }
    }

    /// <summary>
    /// A formula that cannot be read produces no fertilizer and says why.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryCreate_ForANonsenseFormula_Fails()
    {
        FormulaComposition.TryCreate("Nonsense", "Zz9", ConcentrateType.A,
            out Fertilizer? salt, out FormulaProblem? problem).Should().BeFalse();

        salt.Should().BeNull();
        problem.Should().NotBeNull();
    }

    /// <summary>
    /// A salt with no name is refused before anything else is looked at.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryCreate_WithoutAName_Fails()
    {
        FormulaComposition.TryCreate("  ", "KNO3", ConcentrateType.A, out _, out FormulaProblem? problem)
            .Should().BeFalse();

        problem.Should().NotBeNull();
    }

    /// <summary>
    /// The tank suggestion follows the rule the concentrate split already enforces: calcium apart
    /// from sulfate and phosphate.
    /// </summary>
    /// <param name="formula">The formula to place.</param>
    /// <param name="expected">The tank it should be suggested for.</param>
    [Theory]
    [InlineData("Ca(NO3)2*4H2O", ConcentrateType.A)]
    [InlineData("KNO3", ConcentrateType.A)]
    [InlineData("MgSO4*7H2O", ConcentrateType.B)]
    [InlineData("KH2PO4", ConcentrateType.B)]
    [Trait("Category", "Unit")]
    public void SuggestTank_FollowsTheConcentrateRule(string formula, ConcentrateType expected)
    {
        ChemicalFormula.TryParse(formula, out ChemicalFormula? parsed, out _).Should().BeTrue();

        FormulaComposition.SuggestTank(parsed!).Should().Be(expected);
    }

    /// <summary>
    /// A chelate written out as atoms is flagged, because the formula path would offer the ligand's
    /// nitrogen as plant food. Plain salts of the same metals are not flagged.
    /// </summary>
    /// <param name="formula">The formula to judge.</param>
    /// <param name="expected">Whether it should be flagged as a chelate.</param>
    [Theory]
    [InlineData("C10H12N2O8FeNa", true)]
    [InlineData("FeSO4*7H2O", false)]
    [InlineData("CO(NH2)2", false)]
    [InlineData("ZnSO4*7H2O", false)]
    [Trait("Category", "Unit")]
    public void LooksChelated_FlagsAnOrganicLigandHoldingAMetal(string formula, bool expected)
    {
        ChemicalFormula.TryParse(formula, out ChemicalFormula? parsed, out FormulaProblem? problem)
            .Should().BeTrue(because: problem?.ToString());

        FormulaComposition.LooksChelated(parsed!).Should().Be(expected);
    }
}
