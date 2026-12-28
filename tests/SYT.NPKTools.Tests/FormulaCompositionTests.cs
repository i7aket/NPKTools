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

        // Commercial mixtures of isomers and by-products: the label is the composition, there is no formula.
        double? labelIron = id switch { "iron-dtpa" => 11.6, "iron-eddha" => 6, _ => null };

        ChemicalFormula.TryParse(salt.Formula.Value, out ChemicalFormula? formula, out _)
            .Should().Be(labelIron is null);
        double InFormula(string element) =>
            labelIron is { } iron ? (element == "Fe" ? iron : 0) : formula!.PercentOf(element);

        double strength = id switch { "phosphoric-acid-75" => 0.75, "phosphoric-acid-85" => 0.85, _ => 1 };

        // The bag's label is not the ideal double salt, and the label is what is weighed out.
        double tolerance = id == "calcium-nitrate-greenhouse" ? 0.5 : 0.02;

        // A ligand's nitrogen holds the metal and feeds nobody, so a chelate declares none.
        bool chelate = labelIron is not null || FormulaComposition.LooksChelated(formula!);
        (string Element, double Recorded, double InFormula)[] elements =
        [
            ("nitrate N", salt.Nitrogen.Nitrate, chelate ? 0 : formula!.NitratePercent),
            ("ammonium N", salt.Nitrogen.Ammonium, chelate ? 0 : formula!.AmmoniumPercent),
            ("amide N", salt.Nitrogen.Amine, chelate ? 0 : formula!.AmidePercent),
            ("all N", salt.Nitrogen.Value, chelate ? 0 : InFormula("N")),
            ("P", salt.Phosphorus.Value, InFormula("P")),
            ("K", salt.Potassium.Value, InFormula("K")),
            ("Ca", salt.Calcium.Value, InFormula("Ca")),
            ("Mg", salt.Magnesium.Value, InFormula("Mg")),
            ("S", salt.Sulfur.Value, InFormula("S")),
            ("Fe", salt.Iron.Value, InFormula("Fe")),
            ("Cu", salt.Copper.Value, InFormula("Cu")),
            ("Mn", salt.Manganese.Value, InFormula("Mn")),
            ("Zn", salt.Zinc.Value, InFormula("Zn")),
            ("B", salt.Boron.Value, InFormula("B")),
            ("Mo", salt.Molybdenum.Value, InFormula("Mo")),
            ("Cl", salt.Chlorine.Value, InFormula("Cl")),
            ("Si", salt.Silicon.Value, InFormula("Si")),
            ("Se", salt.Selenium.Value, InFormula("Se")),
            ("Na", salt.Sodium.Value, InFormula("Na")),
        ];

        foreach ((string element, double recorded, double inFormula) in elements)
        {
            recorded.Should().BeApproximately(inFormula * strength, tolerance, because: $"{salt.Name.Value}: {element}");
        }
    }

    /// <summary>
    /// The chelate decides up to what pH the iron stays available, so it is part of the label as much as the figure.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Catalogue_RecordsTheIronUnderItsOwnChelate()
    {
        IReadOnlyList<Fertilizer> salts = new FertilizerCollectionBuilder().IronDtpa().IronEddha().Build();

        salts[0].Iron.FeDtpa.Should().Be(11.6);
        salts[1].Iron.FeEddha.Should().Be(6);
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
