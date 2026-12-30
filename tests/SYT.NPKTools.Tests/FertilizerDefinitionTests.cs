using AwesomeAssertions;
using SYT.NPKTools.Catalog;
using SYT.NPKTools.Fertilizers;
using SYT.NPKTools.Recipes;
using Xunit;
using static SYT.NPKTools.Catalog.FertilizerProblemKind;

namespace SYT.NPKTools.Tests;

/// <summary>
/// Covers a fertilizer typed in from its label: what is worked out from the figures, and what is said about them.
/// </summary>
public class FertilizerDefinitionTests
{
    private static LabelLine Element(string nutrient, double percent, string? chelate = null) =>
        new(nutrient, LabelBasis.Element, percent, chelate);

    private static LabelLine Oxide(string nutrient, double percent) => new(nutrient, LabelBasis.Oxide, percent);

    /// <summary>A bag nothing can be said against, so that a test sees only what it has changed.</summary>
    private static FertilizerDefinition Bag(params LabelLine[] label) => new()
    {
        Id = "shop-calcium-nitrate",
        Name = "Shop calcium nitrate",
        SolubilityGPerL = 1200,
        Label = label.Length > 0 ? label : [Element("N-NO3", 14.4), Element("N-NH4", 1.1), Element("Ca", 19)],
    };

    private static FertilizerProblemKind[] Kinds(FertilizerDefinition definition, params FertilizerDefinition[] others) =>
        [.. definition.Check(others).Select(problem => problem.Kind)];

    // ---------------------------------------------------------------- what the figures come to

    /// <summary>
    /// The factors a label is converted with, against the ones Regulation (EU) 2019/1009 prints to three decimals in
    /// Annex III, Part I, point 10. Silicon is not in it, so that one is worked out here by hand: 28.085 / 60.083.
    /// </summary>
    [Theory]
    [InlineData("P", "P2O5", 0.436)]
    [InlineData("K", "K2O", 0.830)]
    [InlineData("Ca", "CaO", 0.715)]
    [InlineData("Mg", "MgO", 0.603)]
    [InlineData("S", "SO3", 0.400)]
    [InlineData("Na", "Na2O", 0.742)]
    [InlineData("Si", "SiO2", 0.467)]
    [Trait("Category", "Unit")]
    public void ElementPercent_OfAnOxide_FollowsTheRegulation(string nutrient, string oxide, double factor)
    {
        LabelLine.OxideOf(nutrient).Should().Be(oxide);
        Oxide(nutrient, 100).ElementPercent().Should().BeApproximately(100 * factor, 0.06);
        Element(nutrient, 100).ElementPercent().Should().Be(100);
    }

    /// <summary>
    /// A bag typed in as it is printed, in oxides, gives the same grams as its composition in elements. The figures are
    /// those of pure potassium nitrate, monopotassium phosphate and magnesium sulfate, worked out by hand from the
    /// catalogue's.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ToFertilizer_InOxides_GivesTheSameGramsAsInElements()
    {
        FertilizerDefinition[] inOxides =
        [
            Bag(),
            Bag(Element("N-NO3", 13.854), Oxide("K", 46.585)) with { Id = "kno3", Name = "KNO3" },
            Bag(Oxide("P", 52.155), Oxide("K", 34.609)) with { Id = "mkp", Name = "MKP" },
            Bag(Oxide("Mg", 16.352), Oxide("S", 32.483)) with { Id = "mgs", Name = "MgS" },
        ];
        FertilizerCollectionBuilder salts = new FertilizerCollectionBuilder()
            .CalciumNitrateGreenhouse().PotassiumNitrate().Mkp().MagnesiumSulfate();

        double[] Grams(IReadOnlyList<Fertilizer> shelf) =>
        [
            .. RecipeFinder.Find(new RecipeRequest
            {
                Target = NpkTools.CreateTargetParser().Parse("N=150 P=50 K=210 Ca=160 Mg=50 L=100"),
                Fertilizers = shelf,
            }).Recipes[0].Mix.OrderBy(salt => salt.Calcium.Value).ThenBy(salt => salt.Potassium.Value).Select(salt => salt.Weight.Value),
        ];

        double[] expected = Grams(salts.Build());
        double[] actual = Grams(FertilizerCatalog.ToFertilizers(inOxides));

        expected.Should().HaveCount(4);
        actual.Should().HaveCount(4);
        actual.Zip(expected, (a, e) => Math.Abs(a - e)).Should().OnlyContain(off => off < 0.01);
    }

    /// <summary>
    /// Each nutrient, chelate and form lands in its own place, with the id, the name and the tank.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ToFertilizer_KeepsEveryFormApart()
    {
        LabelLine[] label =
        [
            .. LabelLine.Nutrients.Select((nutrient, index) => Element(nutrient, 1 + index)),
            .. LabelLine.Chelates.Select((agent, index) => Element("Fe", 0.1 + index, agent)),
            .. new[] { "Ca", "Mg", "Mn", "Zn", "Cu" }.Select((metal, index) => Element(metal, 0.5 + index, "EDTA")),
        ];
        FertilizerDefinition mix = Bag([.. label.Select(line => line with { Percent = line.Percent / 10 })]) with
        {
            Name = " Mix ",
            Tank = ConcentrateType.B,
        };

        Fertilizer built = mix.ToFertilizer();

        built.CatalogueId.Should().Be("shop-calcium-nitrate");
        built.Name.Value.Should().Be("Mix");
        built.Formula.Value.Should().Be("—");
        built.Type.Should().Be(ConcentrateType.B);
        double[] parts =
        [
            built.Nitrogen.Nitrate, built.Nitrogen.Ammonium, built.Nitrogen.Amide, built.Phosphorus.Value,
            built.Potassium.Value, built.Calcium.CaNonChelated, built.Magnesium.MgNonChelated, built.Sulfur.Value,
            built.Iron.FeNonChelated, built.Manganese.MnNonChelated, built.Zinc.ZnNonChelated, built.Copper.CuNonChelated,
            built.Boron.Value, built.Molybdenum.Value, built.Silicon.Value, built.Selenium.Value, built.Chlorine.Value,
            built.Sodium.Value, built.Iron.FeEdta, built.Iron.FeDtpa, built.Iron.FeEddha, built.Iron.FeHbed,
            built.Calcium.CaEdta, built.Magnesium.MgEdta, built.Manganese.MnEdta, built.Zinc.ZnEdta, built.Copper.CuEdta,
        ];
        parts.Should().Equal(mix.Label.Select(line => line.Percent));
    }

    /// <summary>
    /// The library only knows EDTA for zinc. Another agent is a chelate all the same, and two of them add up.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ToFertilizer_ForAnotherAgentOfZinc_StillCallsItChelated()
    {
        Fertilizer built = Bag(Element("Zn", 5, "DTPA"), Element("Zn", 4, "EDTA"), Element("Zn", 1)).ToFertilizer();

        built.Zinc.ZnEdta.Should().Be(9);
        built.Zinc.ZnNonChelated.Should().Be(1);
    }

    /// <summary>
    /// Without a tank the concentrate chooses one and says that it did. "None" is the same thing in other words.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Tank_None_IsNoTank()
    {
        (Bag() with { Tank = ConcentrateType.None }).Tank.Should().BeNull();
        Bag().ToFertilizer().Type.Should().Be(ConcentrateType.None);
        (Bag() with { Tank = ConcentrateType.A }).ToFertilizer().Type.Should().Be(ConcentrateType.A);
    }

    /// <summary>What cannot be right does not become a fertilizer, and the message says which one and why.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ToFertilizer_WithAnError_Throws()
    {
        Action build = () => Bag(Element("Ca", 101)).ToFertilizer();

        build.Should().Throw<InvalidOperationException>().WithMessage("*Shop calcium nitrate*Ca*0 to 100*");
    }

    // ---------------------------------------------------------------- errors

    /// <summary>A label with nothing wrong gets no remark, neither against itself nor beside another bag.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_AnOrdinaryBag_SaysNothing()
    {
        Kinds(Bag()).Should().BeEmpty();
        Kinds(Bag(), Bag(Element("K", 40)) with { Id = "other", Name = "Other" }).Should().BeEmpty();
    }

    /// <summary>The name is missing, or there already, whatever the case and the spaces around it.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_TheName_HasToBeThereAndBeTheOnlyOne()
    {
        FertilizerDefinition other = Bag(Element("K", 40)) with { Id = "other", Name = " SHOP calcium Nitrate" };

        Kinds(Bag() with { Name = "" }).Should().Equal(NameMissing);
        Kinds(Bag() with { Name = "  " }).Should().Equal(NameMissing);
        Kinds(Bag(), other).Should().Equal(NameRepeated);
        Bag().Check([other])[0].Value.Should().Be("Shop calcium nitrate");
    }

    /// <summary>There is nothing on the label, or only zeros.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_NoNutrientAtAll_IsAnError()
    {
        Kinds(Bag() with { Label = [] }).Should().Equal(NoNutrients);
        Kinds(Bag(Element("N-NO3", 0), Oxide("P", 0))).Should().Equal(NoNutrients);
    }

    /// <summary>A figure outside 0 to 100, or none at all.</summary>
    /// <param name="percent">What was typed.</param>
    [Theory]
    [InlineData(-0.1)]
    [InlineData(100.1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [Trait("Category", "Unit")]
    public void Check_AFigureThatIsNoPercentage_IsAnError(double percent)
    {
        FertilizerProblem problem = Bag(Element("Ca", 19), Element("Mg", percent)).Check().Should().ContainSingle().Subject;

        problem.Kind.Should().Be(PercentOutOfRange);
        problem.Value.Should().Be("Mg");
        problem.IsError.Should().BeTrue();
    }

    /// <summary>
    /// More than 100% in elements. An honest label of potassium chloride goes over it in oxides: 63.2% K₂O and 47.5% Cl
    /// make 110.7, because the oxygen is not in the bag.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_TheTotal_IsCountedInElements()
    {
        Kinds(Bag(Element("Ca", 60), Element("Cl", 41))).Should().Equal(TotalOver100, HighChloride);
        Kinds(Bag(Oxide("K", 63.2), Element("Cl", 47.5))).Should().Equal(HighChloride);

        // Worked out from the formula, which comes to a hair over 100 in floating point.
        ChemicalFormula.TryParse("NaCl", out ChemicalFormula? salt, out _).Should().BeTrue();
        Kinds(Bag(Element("Na", salt!.PercentOf("Na")), Element("Cl", salt.PercentOf("Cl")))).Should().Equal(HighChloride);
    }

    /// <summary>
    /// One nutrient twice, be it once as an element and once as an oxide. Two chelating agents of one metal are two things.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_ANutrientTwice_IsAnError()
    {
        Kinds(Bag(Element("P", 10), Oxide("P", 23))).Should().Equal(NutrientRepeated);
        Kinds(Bag(Element("Fe", 3, "EDTA"), Element("Fe", 2, "EDTA"))).Should().Equal(NutrientRepeated);
        Kinds(Bag(Element("Fe", 3, "EDTA"), Element("Fe", 3, "DTPA"))).Should().BeEmpty();
        Bag(Element("P", 10), Oxide("P", 23)).Check()[0].Value.Should().Be("P");
    }

    /// <summary>A formula that cannot be read, or is over 200 characters.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_AFormulaThatCannotBeRead_IsAnError()
    {
        Kinds(Bag() with { Formula = "Ca(NO3" }).Should().Equal(FormulaUnreadable);
        Kinds(Bag() with { Formula = string.Concat(Enumerable.Repeat("KNO3*", 41)) }).Should().Equal(FormulaUnreadable);
        (Bag() with { Formula = "Ca(Xx)2" }).Check()[0].Value.Should().Be("Xx");
        Kinds(Bag() with { Formula = " " }).Should().BeEmpty();
    }

    /// <summary>A value the format does not have. Skipped, it would be a nutrient that is there and not counted.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_WhatTheFormatDoesNotHave_IsAnError()
    {
        FertilizerProblem unknown = Bag(Element("Ca", 19), Element("N", 15.5)).Check().Should().ContainSingle().Subject;
        unknown.Kind.Should().Be(NutrientUnknown);
        unknown.Value.Should().Be("N");

        Kinds(Bag(Element("Fe", 6, "edta"))).Should().Equal(ChelateUnknown);
        Kinds(Bag(Element("K", 6, "EDTA"))).Should().Equal(ChelateUnknown);
        Kinds(Bag(Oxide("Fe", 6))).Should().Equal(NoOxideForm);
        Kinds(Bag(Oxide("N-NO3", 6))).Should().Equal(NoOxideForm);
    }

    /// <summary>
    /// A number that no name stands for, which code can put in any enumeration. Taken for the nearest thing it would be an
    /// oxide, a solid or tank A, and nobody would hear of it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_AValueOutsideItsEnumeration_IsAnError()
    {
        FertilizerDefinition[] wrong =
        [
            Bag() with { Kind = (FertilizerKind)2 },
            Bag() with { Tank = (ConcentrateType)3 },
            Bag(Element("N-NO3", 14.4), new("Ca", (LabelBasis)5, 19)),
        ];

        wrong.Select(bag => Kinds(bag)).Should().AllBeEquivalentTo(new[] { ValueUnknown });
        wrong.Select(bag => bag.Check()[0].Value).Should().Equal("Kind", "Tank", "As");
        wrong.Should().AllSatisfy(bag =>
        {
            FluentActions.Invoking(() => bag.ToFertilizer()).Should().Throw<InvalidOperationException>();
            FluentActions.Invoking(() => FertilizerCatalog.Write([bag])).Should().Throw<ArgumentException>();
        });
        FluentActions.Invoking(() => new LabelLine("Ca", (LabelBasis)5, 19).ElementPercent()).Should().Throw<InvalidOperationException>();
    }

    /// <summary>The id goes in links and is what a saved recipe finds the salt by.</summary>
    /// <param name="id">An id that would not come back whole.</param>
    [Theory]
    [InlineData("")]
    [InlineData("Shop")]
    [InlineData("shop.nitrate")]
    [InlineData("shop~nitrate")]
    [InlineData("shop--nitrate")]
    [InlineData("-shop")]
    [InlineData("shop\n")]
    [InlineData("селитра")]
    [InlineData("a234567890b234567890c234567890d234567890e234567890f234567890g234567890h2345678901")]
    [Trait("Category", "Unit")]
    public void Check_AnIdThatDoesNotFitALink_IsAnError(string id) =>
        Kinds(Bag() with { Id = id }).Should().Equal(IdInvalid);

    /// <summary>
    /// One id is one composition, for good. The id of a built-in salt decides, among other things, what may share a stock
    /// bottle, so nothing else can have it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_AnIdInUse_IsAnError()
    {
        Kinds(Bag(), Bag(Element("K", 40)) with { Name = "Other" }).Should().Equal(IdRepeated);

        FertilizerProblem taken = (Bag() with { Id = "boric-acid" }).Check().Should().ContainSingle().Subject;
        taken.Kind.Should().Be(IdOfBuiltIn);
        taken.Value.Should().Be("Boric Acid");

        Kinds(Bag() with { Id = "calcium-nitrate-greenhouse" }).Should().BeEmpty(because: "it is that salt, under another name");
    }

    /// <summary>A density or a solubility of zero or less is no quantity.</summary>
    /// <param name="value">What was typed.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [Trait("Category", "Unit")]
    public void Check_ADensityOrSolubilityThatIsNoQuantity_IsAnError(double value)
    {
        Kinds(Bag() with { DensityKgPerL = value }).Should().Equal(DensityOutOfRange);
        Kinds(Bag() with { SolubilityGPerL = value }).Should().Equal(SolubilityOutOfRange);
    }

    /// <summary>Everything wrong is said at once, not one thing for each attempt.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_SaysEverythingAtOnceErrorsFirst()
    {
        FertilizerDefinition wrong = Bag(Element("P", 28), Element("Mg", -1)) with { Name = "", SolubilityGPerL = null, Formula = "?" };

        Kinds(wrong).Should().Equal(NameMissing, PercentOutOfRange, FormulaUnreadable, LooksLikeOxide, SolubilityMissing);
    }

    // ---------------------------------------------------------------- warnings

    /// <summary>
    /// The same composition under another name, though one label is in oxides and rounded. Not when one element differs,
    /// even a trace: 0.05% of copper and 0.09 are two products.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_TheCompositionOfAnother_IsAWarning()
    {
        FertilizerDefinition mkp = Bag(Oxide("P", 52), Oxide("K", 34), Element("Cu", 0.05)) with { Id = "mkp", Name = "MKP" };
        FertilizerDefinition same = Bag(Element("P", 22.7), Element("K", 28.2), Element("Cu", 0.05));

        FertilizerProblem warning = same.Check([mkp]).Should().ContainSingle().Subject;
        warning.Kind.Should().Be(SameComposition);
        warning.Value.Should().Be("MKP");
        warning.IsError.Should().BeFalse();

        Kinds(Bag(Element("P", 22.7), Element("K", 28.2), Element("Cu", 0.09)), mkp).Should().BeEmpty();
        Kinds(Bag(Element("P", 22.7), Element("K", 28.2)), mkp).Should().BeEmpty();
        Kinds(Bag(Element("P", 22.7), Element("K", 28.2), Element("Cu", 0.05, "EDTA")), mkp).Should().BeEmpty();
    }

    /// <summary>
    /// More than 27% P or 53% K as an element: somebody has typed the oxide. Monoammonium phosphate and potassium
    /// chloride, the richest dry salts of the catalogue, stay under.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_TooMuchForAnElement_LooksLikeAnOxide()
    {
        FertilizerProblem warning = Bag(Element("P", 52), Element("K", 54)).Check().Single(problem => !problem.IsError);
        warning.Kind.Should().Be(LooksLikeOxide);
        warning.Value.Should().Be("P, K");

        Kinds(Bag(Element("P", 27.1))).Should().Equal(LooksLikeOxide);
        Kinds(Bag(Element("K", 53.1))).Should().Equal(LooksLikeOxide);
        Kinds(Bag(Element("P", 27))).Should().BeEmpty();
        Kinds(Bag(Element("K", 53))).Should().BeEmpty();
        Kinds(Bag(Oxide("P", 61.7))).Should().BeEmpty(because: "that is 26.9% P");
    }

    /// <summary>
    /// The label and the formula are half a point apart: another grade, or another figure. A mistake of the oxide kind that
    /// stays under 27% P shows here.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_ALabelThatIsNotItsFormula_IsAWarning()
    {
        FertilizerProblem warning = (Bag() with { Formula = "Ca(NO3)2*4H2O" }).Check().Should().ContainSingle().Subject;
        warning.Kind.Should().Be(FormulaDisagrees);
        warning.Value.Should().Be("N-NO3, N-NH4, Ca");

        // 13.854% N and 38.672% K.
        Kinds(Bag(Element("N-NO3", 13.4), Oxide("K", 46)) with { Formula = "KNO₃" }).Should().BeEmpty();
        Kinds(Bag(Element("N-NO3", 13.3), Oxide("K", 46)) with { Formula = "KNO₃" }).Should().Equal(FormulaDisagrees);
        Kinds(Bag(Oxide("Mg", 16), Element("S", 13)) with { Formula = "MgSO4*7H2O" }).Should().BeEmpty();
        Kinds(Bag(Element("Mg", 16), Element("S", 13)) with { Formula = "MgSO4*7H2O" }).Should().Equal(FormulaDisagrees);
    }

    /// <summary>The nitrogen of a chelating agent holds the metal and feeds nothing, so it is not missing from the label.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_TheFormulaOfAChelate_DoesNotAskForItsNitrogen() =>
        Kinds(Bag(Element("Fe", 13.3, "EDTA"), Element("Na", 5.5)) with { Formula = "C10H12N2O8NaFe*3H2O" }).Should().BeEmpty();

    /// <summary>Urea, whose nitrogen is unreliable in hydroponics, in any amount.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_Urea_IsAWarning() =>
        Kinds(Bag(Element("N-NO3", 5), Element("N-urea", 0.5))).Should().Equal(HasUrea);

    /// <summary>
    /// Chloride from 3%, where Regulation (EU) 2019/1009 no longer lets a label say "poor in chloride".
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_MuchChloride_IsAWarning()
    {
        Kinds(Bag(Element("K", 40), Element("Cl", 3))).Should().Equal(HighChloride);
        Kinds(Bag(Element("K", 40), Element("Cl", 2.9))).Should().BeEmpty();
    }

    /// <summary>A liquid without a density. A solid needs none.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_ALiquidWithoutADensity_IsAWarning()
    {
        Kinds(Bag() with { Kind = FertilizerKind.Liquid }).Should().Equal(DensityMissing);
        Kinds(Bag() with { Kind = FertilizerKind.Liquid, DensityKgPerL = 1.3 }).Should().BeEmpty();
    }

    /// <summary>Without a solubility nobody can say whether a concentrate dissolves.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_NoSolubility_IsAWarning() =>
        Kinds(Bag() with { SolubilityGPerL = null }).Should().Equal(SolubilityMissing);

    /// <summary>
    /// A label prints the total iron and the chelated iron one under the other. Typed in as two lines that is twice the
    /// iron, and the crop gets half.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_ATotalBesideTheChelatedPart_IsAWarning()
    {
        FertilizerProblem warning = Bag(Element("Fe", 6), Element("Fe", 5.4, "EDDHA")).Check().Should().ContainSingle().Subject;
        warning.Kind.Should().Be(ChelateInTotal);
        warning.Value.Should().Be("Fe");

        Kinds(Bag(Element("Fe", 0.6), Element("Fe", 5.4, "EDDHA"))).Should().BeEmpty(because: "a total is not less than its part");
        Kinds(Bag(Element("Fe", 6))).Should().BeEmpty();
    }

    /// <summary>
    /// Which kinds stop a fertilizer. Written out, so that a new one gets its place here on purpose.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void IsError_IsTrueForEverythingButTheWarnings() =>
        Enum.GetValues<FertilizerProblemKind>().Where(kind => !new FertilizerProblem(kind, "").IsError).Should().BeEquivalentTo(
        [
            SameComposition, LooksLikeOxide, ChelateInTotal, FormulaDisagrees, HasUrea, HighChloride, DensityMissing, SolubilityMissing,
        ]);
}
