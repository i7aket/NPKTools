using AwesomeAssertions;
using SYT.NPKTools.Nutrients;
using Xunit;

namespace SYT.NPKTools.Tests;

/// <summary>
/// Covers estimating electrical conductivity from a solution's ions.
/// </summary>
/// <remarks>
/// EC is the one figure in this library that can be checked against an external authority, so the central
/// tests do exactly that: the certified KCl conductivity standards at 25 °C — 147, 1412 and 12,880 µS/cm
/// for 0.001, 0.01 and 0.1 M — are the same reference solutions conductivity meters are calibrated
/// against. Pinning the model's error against them is worth more than any internally consistent assertion,
/// and it is what stops a future change to the coefficients from passing unnoticed. The standards are one salt
/// in water, so they are checked through <see cref="WaterProfile"/>; a finished feed has its own table below.
/// </remarks>
public class ConductivityTests
{
    /// <summary>
    /// Builds a potassium chloride solution at a given molarity, in ppm of each element.
    /// </summary>
    private static Ppm PotassiumChloride(double molarity) => new PpmBuilder()
        .AddK(molarity * 39098)      // mol/L × g/mol × 1000 mg/g
        .AddCl(molarity * 35450)
        .AddLiters(100)
        .Build();

    /// <summary>The same solution read as water, which is what the certified standards are.</summary>
    private static ConductivityEstimate Standard(double molarity) => new WaterProfileBuilder()
        .AddK(molarity * 39098)
        .AddCl(molarity * 35450)
        .Build()
        .EstimateConductivity();

    /// <summary>
    /// Builds a solution from the figures a table prints, in mmol/L.
    /// </summary>
    private static Ppm Millimolar(
        double ammonium, double k, double ca, double mg, double nitrate, double sulfate, double phosphate,
        double na = 0, double cl = 0) => new PpmBuilder()
        .AddAmmonium(ammonium * 14.007).AddK(k * 39.098).AddCa(ca * 40.078).AddMg(mg * 24.305)
        .AddNitrate(nitrate * 14.007).AddS(sulfate * 32.06).AddP(phosphate * 30.974)
        .AddNa(na * 22.990).AddCl(cl * 35.45)
        .AddLiters(100)
        .Build();

    // ---------------------------------------------------------------- against finished solutions

    /// <summary>
    /// The six greenhouse solutions of Wageningen thesis 121235 that the factor for a finished feed was
    /// chosen on: rows 7 to 9 of table 1.4 and the feeds of chapters 4, 5 and 6. Only the first is a measurement.
    /// </summary>
    /// <remarks>
    /// Table 1.4 gives ammonium for the two recommended solutions as below 0.5, and 0.5 is used. Chapter 5
    /// names no ammonium at all; 1 mmol/L is what the charge balance of its six figures asks for.
    /// </remarks>
    [Theory]
    [InlineData("peaty substrates, measured", 2.3, 1.2, 4.6, 4.2, 3.2, 11.4, 3.2, 1.7, 1.8, 1.3)]
    [InlineData("tomato, recommended", 4.0, 0.5, 8, 10, 4.5, 23, 6.8, 1)]
    [InlineData("rose, recommended", 2.2, 0.5, 5, 5, 3, 12.5, 3, 0.9)]
    [InlineData("tomato, recirculated", 3.0, 0, 7, 7, 3.5, 17, 5, 1)]
    [InlineData("tomato, feed", 1.7, 0.5, 7, 3.5, 1, 10.5, 2.25, 1.5)]
    [InlineData("cucumber, feed", 1.7, 1, 6.5, 2.75, 1, 12, 1, 1)]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_PublishedGreenhouseSolutions_IsWithinTenPercent(
        string solution, double published,
        double ammonium, double k, double ca, double mg, double nitrate, double sulfate, double phosphate,
        double na = 0, double cl = 0)
    {
        // Act
        ConductivityEstimate result =
            Millimolar(ammonium, k, ca, mg, nitrate, sulfate, phosphate, na, cl).EstimateConductivity();

        // Assert
        (result.MilliSiemensPerCm / published).Should().BeInRange(0.9, 1.1, solution);
        result.IsWithinValidatedRange.Should().BeTrue(solution);
    }

    /// <summary>
    /// The 34 advised solutions of Wageningen brochure 191 (edepot.wur.nl/456342), pages 23 to 32. The factor was
    /// not chosen on these, so they are the check on it, and they reach down to an EC of 0.7.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_AdvisedSolutionsTheFactorWasNotChosenOn_AgreesWithThePublishedEc()
    {
        // Arrange — EC, then NH4, K, Ca, Mg, NO3, SO4, H2PO4 in mmol/L; c is a closed system, o an open one
        (string Name, double Ec, Ppm Solution)[] table =
        [
            ("anthurium c", 0.8, Millimolar(0.3, 3.5, 0.9, 0.7, 4.7, 0.8, 0.7)),
            ("anthurium o", 1.1, Millimolar(0.3, 3.9, 1.3, 1, 6.4, 0.8, 0.8)),
            ("aster c", 1.1, Millimolar(0.75, 4.4, 1.5, 0.6, 7.25, 0.7, 0.7)),
            ("aster o", 1.8, Millimolar(1, 7.5, 3.5, 1, 13, 1.25, 1.25)),
            ("aubergine c", 1.7, Millimolar(1, 6.5, 2.25, 1.5, 11.75, 1.125, 1)),
            ("aubergine o", 2.1, Millimolar(1.5, 6.75, 3.25, 2.5, 15.5, 1.5, 1.25)),
            ("bean c", 1.3, Millimolar(1, 5.25, 2, 0.75, 9.45, 0.7, 0.9)),
            ("bean o", 1.8, Millimolar(1, 6.25, 3.25, 1.25, 12, 1.5, 1.25)),
            ("bouvardia c", 1.5, Millimolar(1, 5.5, 2.5, 0.7, 10.5, 0.7, 1)),
            ("bouvardia o", 1.7, Millimolar(1, 6, 3.5, 1.3, 12.15, 1.6, 1.25)),
            ("courgette c", 1.4, Millimolar(1, 5.25, 1.75, 1.275, 9.6, 0.9, 0.9)),
            ("courgette o", 2.2, Millimolar(1.25, 7.25, 3.625, 2, 16, 1.25, 1.25)),
            ("cucumber c", 1.7, Millimolar(1, 6.5, 2.75, 1, 11.75, 1, 1.25)),
            ("cucumber o", 2.2, Millimolar(1.25, 8, 4, 1.375, 16, 1.375, 1.25)),
            ("dianthus c", 1.1, Millimolar(0.75, 4.4, 1.5, 0.6, 7.25, 0.7, 0.7)),
            ("dianthus o", 1.8, Millimolar(1, 6.75, 3.5, 1, 13, 1.25, 1.25)),
            ("gerbera c", 1.1, Millimolar(0.75, 4.5, 1.6, 0.4, 7.25, 0.7, 0.6)),
            ("gerbera o", 1.6, Millimolar(1.5, 5.5, 3, 1, 11.25, 1.25, 1.25)),
            ("gypsophila c", 1.3, Millimolar(0.75, 3.5, 2.5, 1, 9, 0.75, 0.75)),
            ("gypsophila o", 1.6, Millimolar(0.75, 4.25, 3.5, 1.5, 12, 1, 1)),
            ("hippeastrum c", 1.0, Millimolar(0.5, 4, 1.2, 0.6, 6.3, 0.6, 0.6)),
            ("hippeastrum o", 1.8, Millimolar(1.25, 7, 3, 1, 12.6, 1.2, 1.25)),
            ("lettuce", 2.6, Millimolar(1.25, 11, 4.5, 1, 19, 1.125, 2)),
            ("melon c", 1.5, Millimolar(1, 6.5, 2.75, 1, 11.75, 1, 1.25)),
            ("melon o", 2.2, Millimolar(1.25, 8, 4, 1.375, 16, 1.375, 1.25)),
            ("pepper c", 1.6, Millimolar(0.5, 5.75, 3.5, 1.125, 12.5, 1, 1)),
            ("pepper o", 2.1, Millimolar(0.5, 6.75, 5, 1.5, 15.5, 1.75, 1.25)),
            ("pot plants", 1.6, Millimolar(1.1, 5.5, 3, 0.75, 10.6, 1, 1.5)),
            ("propagation", 2.4, Millimolar(1.25, 6.75, 4.5, 3, 16.75, 2.5, 1.25)),
            ("rose c", 0.7, Millimolar(0.8, 2.2, 0.8, 0.6, 4.3, 0.5, 0.5)),
            ("rose o", 1.6, Millimolar(1, 4.5, 3.25, 1.5, 11.25, 1.25, 1.25)),
            ("strawberry", 1.5, Millimolar(0.5, 5.25, 2.75, 1.125, 10, 1.125, 1.25)),
            ("tomato c", 1.6, Millimolar(1, 6.5, 2.75, 1, 10.75, 1.5, 1.25)),
            ("tomato o", 2.6, Millimolar(1.2, 9.5, 5.4, 2.4, 16, 4.4, 1.5)),
        ];

        // Act
        double[] errors = [.. table.Select(row =>
            row.Solution.EstimateConductivity().MilliSiemensPerCm / row.Ec - 1)];

        // Assert — the figures the documentation quotes
        errors.Should().HaveCount(34);
        errors.Average().Should().BeInRange(-0.01, 0.01);
        errors.Count(error => Math.Abs(error) <= 0.1).Should().Be(32);
        errors.Should().OnlyContain(error => Math.Abs(error) < 0.12);
    }

    /// <summary>
    /// A solution half as strong again as the strongest one checked. Row 6 of the same table, at an EC of 6.5,
    /// still reads a fifth high, so past the checked range the figure has to say that it is one.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_StrongerThanAnySolutionChecked_IsOutsideTheValidatedRange()
    {
        // Act — the recommended tomato solution, times 1.5
        ConductivityEstimate result = Millimolar(0.75, 12, 15, 6.75, 34.5, 10.2, 1.5).EstimateConductivity();

        // Assert
        result.IonicStrength.Should().BeLessThan(0.1);
        result.IsWithinValidatedRange.Should().BeFalse();
    }

    // ---------------------------------------------------------------- against the standards

    /// <summary>
    /// The two standards that bracket a real nutrient solution's ionic strength. Within half a percent is
    /// well inside a meter's own tolerance, and it is the claim the whole feature rests on.
    /// </summary>
    [Theory]
    [InlineData(0.001, 147.0)]
    [InlineData(0.01, 1412.0)]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_AtTheCertifiedKclStandards_IsWithinHalfAPercent(
        double molarity,
        double certifiedMicroSiemens)
    {
        // Act
        ConductivityEstimate result = Standard(molarity);

        // Assert
        double relativeError = result.MicroSiemensPerCm / certifiedMicroSiemens - 1;
        Math.Abs(relativeError).Should().BeLessThan(0.005);
    }

    /// <summary>
    /// The third standard is ten times stronger than any feed, and the model reads about 4% low there. It is
    /// asserted rather than ignored so the boundary of usefulness is a fact in the test suite instead of a
    /// claim in a comment.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_WellAboveNutrientStrength_ReadsAboutFourPercentLow()
    {
        // Act
        ConductivityEstimate result = Standard(0.1);

        // Assert
        (result.MicroSiemensPerCm / 12880).Should().BeInRange(0.94, 0.97);
    }

    /// <summary>
    /// The uncorrected sum has to stay available and has to be the larger figure, because it is the
    /// physically exact one at infinite dilution and the correction is the only modelled step. At 0.01 M the
    /// gap is the 6% by which limiting conductivities overstate a real solution.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_IdealSum_IsAnUpperBoundOnTheEstimate()
    {
        // Act
        ConductivityEstimate result = Standard(0.01);

        // Assert
        result.IdealMicroSiemensPerCm.Should().BeApproximately(1498, 2);
        result.IdealMicroSiemensPerCm.Should().BeGreaterThan(result.MicroSiemensPerCm);
        result.Correction.Should().BeInRange(0.94, 0.95);
    }

    // ---------------------------------------------------------------- ionic strength

    /// <summary>
    /// Ionic strength is ½Σcz², so a divalent salt has four times the strength per mole its concentration
    /// suggests. It drives the correction, so getting it wrong would bias every estimate.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_IonicStrength_CountsDivalentIonsFourTimes()
    {
        // Arrange — 1 mM of magnesium sulfate: Mg²⁺ and SO₄²⁻, so I = ½(1×4 + 1×4) = 4 mM
        Ppm magnesiumSulfate = new PpmBuilder()
            .AddMg(24.305).AddS(32.06)
            .AddLiters(100)
            .Build();

        // Act
        ConductivityEstimate result = magnesiumSulfate.EstimateConductivity();

        // Assert
        result.IonicStrength.Should().BeApproximately(0.004, 1e-5);
    }

    /// <summary>
    /// A working feed sits around 0.02–0.04 M, and the correction near 0.81 is the ions' interaction, 0.91, times
    /// the factor for a finished feed, 0.89. The figures are pinned because the docs quote them.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_TypicalFeed_HasTheIonicStrengthAndCorrectionTheDocsQuote()
    {
        // Arrange — N150 P50 K210 Ca160 Mg50 S65, the recipe used throughout the documentation
        Ppm feed = new PpmBuilder()
            .AddNitrate(150).AddP(50).AddK(210).AddCa(160).AddMg(50).AddS(65)
            .AddLiters(100)
            .Build();

        // Act
        ConductivityEstimate result = feed.EstimateConductivity();

        // Assert
        result.IonicStrength.Should().BeApproximately(0.025, 0.001);
        result.Correction.Should().BeApproximately(0.813, 0.002);
        result.MilliSiemensPerCm.Should().BeApproximately(1.82, 0.005);
    }

    // ---------------------------------------------------------------- what does not conduct

    /// <summary>
    /// The case that shows why EC is a poor proxy for feed strength: a solution of urea carries a great deal
    /// of nitrogen and reads as pure water, because an uncharged molecule cannot carry current.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_NitrogenAsUrea_ReadsAsPureWater()
    {
        // Arrange
        Ppm urea = new PpmBuilder().AddAmide(150).AddLiters(100).Build();

        // Act
        ConductivityEstimate result = urea.EstimateConductivity();

        // Assert
        urea.AsMillimolar().Nitrogen.Should().BeApproximately(10.7, 0.1);
        result.MicroSiemensPerCm.Should().Be(0);
    }

    /// <summary>
    /// Micronutrients are excluded from the calculation, matching <see cref="IonBalance"/>. Asserted so the
    /// omission is deliberate and visible rather than an oversight someone later "fixes" without reading why.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_MicronutrientsAlone_ContributeNothing()
    {
        // Arrange
        Ppm micros = new PpmBuilder()
            .AddFe(3).AddCu(0.05).AddMn(0.5).AddZn(0.15).AddB(0.5).AddMo(0.05).AddSi(10).AddSe(0.01)
            .AddLiters(100)
            .Build();

        // Act
        ConductivityEstimate result = micros.EstimateConductivity();

        // Assert
        result.MicroSiemensPerCm.Should().Be(0);
        result.IonicStrength.Should().Be(0);
    }

    // ---------------------------------------------------------------- per-ion shares

    /// <summary>
    /// The shares must add up to the ideal sum, or the breakdown would not be a breakdown. It is what
    /// answers "what is driving my EC" — usually nitrate, at about a third.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_PerIonShares_SumToTheIdealTotal()
    {
        // Arrange
        Ppm feed = new PpmBuilder()
            .AddNitrate(150).AddP(50).AddK(210).AddCa(160).AddMg(50).AddS(65).AddNa(20).AddCl(25)
            .AddLiters(100)
            .Build();

        // Act
        ConductivityEstimate result = feed.EstimateConductivity();

        // Assert
        double sum = result.Potassium + result.Calcium + result.Magnesium + result.Ammonium
            + result.Sodium + result.Nitrate + result.Phosphate + result.Sulfate + result.Chloride;

        sum.Should().BeApproximately(result.IdealMicroSiemensPerCm, 1e-9);
        result.Nitrate.Should().BeGreaterThan(result.Phosphate,
            "a mole of nitrate conducts twice what a mole of dihydrogen phosphate does");
    }

    /// <summary>
    /// Identical ppm need not mean identical EC, which is the reason this is computed per ion rather than
    /// scaled from total dissolved solids. A single factor could not tell these two apart.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_SamePpmDifferentIons_ReadDifferently()
    {
        // Arrange — 100 ppm of sulfur against 100 ppm of phosphorus
        Ppm asSulfate = new PpmBuilder().AddS(100).AddLiters(100).Build();
        Ppm asPhosphate = new PpmBuilder().AddP(100).AddLiters(100).Build();

        // Act & Assert
        asSulfate.EstimateConductivity().IdealMicroSiemensPerCm
            .Should().BeGreaterThan(asPhosphate.EstimateConductivity().IdealMicroSiemensPerCm * 3);
    }

    // ---------------------------------------------------------------- outside the validated range

    /// <summary>
    /// More salt must always read as more conductivity. The correction was a defect here: left to grow with
    /// √I it turned the estimate downwards past I ≈ 1.1 and reached exactly zero at I ≈ 3.3, so a strong
    /// solution reported less conductivity than a weak one and eventually none at all — silently, with no
    /// NaN and no exception.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_AcrossThreeOrdersOfConcentration_NeverDecreases()
    {
        // Arrange
        double[] molarities = [0.001, 0.01, 0.1, 0.5, 1.0, 2.5, 3.5, 10.0];

        // Act
        double[] readings = [.. molarities.Select(m =>
            PotassiumChloride(m).EstimateConductivity().MicroSiemensPerCm)];

        // Assert
        readings.Should().BeInAscendingOrder();
        readings.Should().AllSatisfy(r => r.Should().BeGreaterThan(0));
    }

    /// <summary>
    /// The case that makes this matter: reading the EC of a concentrate tank rather than the finished feed.
    /// A working solution at 1:100 sits an order of magnitude past anything the model was anchored on, so the
    /// flag has to say so — there is no useful number to give there.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_AConcentrateTank_IsReportedAsOutsideTheValidatedRange()
    {
        // Arrange — the documentation's feed, and the same feed at concentrate strength
        Ppm feed = new PpmBuilder()
            .AddNitrate(150).AddP(50).AddK(210).AddCa(160).AddMg(50).AddS(65)
            .AddLiters(100)
            .Build();
        Ppm concentrate = new PpmBuilder()
            .AddNitrate(15000).AddP(5000).AddK(21000).AddCa(16000).AddMg(5000).AddS(6500)
            .AddLiters(100)
            .Build();

        // Act
        ConductivityEstimate atWorkingStrength = feed.EstimateConductivity();
        ConductivityEstimate atTankStrength = concentrate.EstimateConductivity();

        // Assert
        atWorkingStrength.IsWithinValidatedRange.Should().BeTrue();
        atTankStrength.IsWithinValidatedRange.Should().BeFalse();
        atTankStrength.IonicStrength.Should()
            .BeGreaterThan(ConductivityEstimate.ValidatedIonicStrength * 10);
    }

    /// <summary>
    /// The correction stops changing at the top of the anchored range, so it can never reach zero — the value
    /// that produced an EC of 0 µS/cm for a saturated solution.
    /// </summary>
    [Theory]
    [InlineData(0.5)]
    [InlineData(3.5)]
    [InlineData(50.0)]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_FarOutsideTheRange_KeepsTheCorrectionFrozenRatherThanZero(double molarity)
    {
        // Act
        ConductivityEstimate result = PotassiumChloride(molarity).EstimateConductivity();

        // Assert — the correction at I = 0.1, held constant above it
        result.Correction.Should().BeApproximately(0.89 * (1 - 0.55 * Math.Sqrt(0.1)), 1e-9);
        result.MicroSiemensPerCm.Should().BeGreaterThan(0);
        result.IsWithinValidatedRange.Should().BeFalse();
    }

    /// <summary>
    /// Freezing the correction must not disturb the anchored range, which is where every real solution lives
    /// and where the model's accuracy claims come from.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_InsideTheRange_IsUnaffectedByTheClamp()
    {
        // Act & Assert — the two certified standards that bracket a real feed, unchanged
        (Standard(0.001).MicroSiemensPerCm / 147).Should()
            .BeApproximately(1, 0.005);
        (Standard(0.01).MicroSiemensPerCm / 1412).Should()
            .BeApproximately(1, 0.005);
    }

    // ---------------------------------------------------------------- TDS

    /// <summary>
    /// A TDS meter measures conductivity and multiplies by a convention, which is why two meters disagree by
    /// 40% on one solution while both being right. The scale is a parameter for that reason.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void AsTdsPpm_ScalesTheConductivityByTheMetersOwnConvention()
    {
        // Arrange
        ConductivityEstimate result = PotassiumChloride(0.01).EstimateConductivity();

        // Act & Assert
        result.AsTdsPpm().Should().BeApproximately(result.MilliSiemensPerCm * 500, 1e-9);
        result.AsTdsPpm(700).Should().BeApproximately(result.MilliSiemensPerCm * 700, 1e-9);
        result.AsTdsPpm(700).Should().BeApproximately(result.AsTdsPpm() * 1.4, 1e-6);
    }

    /// <summary>
    /// A scale of zero or less would silently produce a meaningless reading.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-500)]
    [Trait("Category", "Unit")]
    public void AsTdsPpm_NonPositiveScale_Throws(double scale)
    {
        // Arrange
        ConductivityEstimate result = PotassiumChloride(0.01).EstimateConductivity();

        // Act
        Action act = () => result.AsTdsPpm(scale);

        // Assert
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName(nameof(scale));
    }

    /// <summary>
    /// Guards the entry point.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EstimateConductivity_NullProfile_Throws()
    {
        // Act & Assert
        ((Action)(() => PpmExtensions.EstimateConductivity(null!)))
            .Should().Throw<ArgumentNullException>();
    }
}
