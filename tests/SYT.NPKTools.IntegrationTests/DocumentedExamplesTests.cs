using System.Globalization;
using AwesomeAssertions;
using SYT.NPKTools.Catalog;
using SYT.NPKTools.Concentrates;
using SYT.NPKTools.Fertilizers;
using SYT.NPKTools.Nutrients;
using SYT.NPKTools.Optimization;
using SYT.NPKTools.Recipes;
using Xunit;

namespace SYT.NPKTools.IntegrationTests;

/// <summary>
/// The worked examples from <c>docs/examples.md</c>, and the ones with figures from the other pages, as tests.
/// </summary>
/// <remarks>
/// <para>
/// Documentation examples rot: an API moves, the prose stays, and a reader loses an afternoon to a
/// snippet that has not compiled for two releases. These are the same examples the document walks
/// through, so the build fails rather than the reader.
/// </para>
/// <para>
/// They are written the way a caller would write them — factory methods, no test doubles, no internals —
/// which is also what makes them worth reading. If one of these needs a helper to work, the API needs
/// the helper.
/// </para>
/// </remarks>
public class DocumentedExamplesTests
{
    /// <summary>
    /// The shortest thing that works: a target string in, weights out.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_TheShortestThingThatWorks()
    {
        IPpmTargetParser parser = NpkTools.CreateTargetParser();
        IFertilizerOptimizationService optimizer = NpkTools.CreateOptimizationService();

        PpmTarget target = parser.Parse("N=150 P=50 K=210 Ca=160 Mg=50 S=65 L=100");
        Solutions recipes = optimizer.FindMacroSolutions(target);

        recipes.Should().NotBeEmpty(because: "the preset catalogue can reach an ordinary feed");

        Solution recipe = recipes[0];
        recipe.WaterLiters.Should().Be(100);
        recipe.Should().OnlyContain(salt => salt.Weight.Value > 0);

        IPpmCalculationService calculator = NpkTools.CreatePpmCalculator();
        recipes.Should().OnlyContain(
            each => Math.Abs(calculator.CalculatePpm(each, each.WaterLiters).Sulfur.Value - 65) < 0.1,
            because: "every recipe hits the target, sulfur included");
    }

    // The shelf of the README and of the ready-made targets, which is what the calculator opens with.
    private static IReadOnlyList<Fertilizer> UsualShelf() => new FertilizerCollectionBuilder()
        .CalciumNitrateGreenhouse().PotassiumNitrate().Mkp().MagnesiumSulfate().Sop().Mag()
        .IronEdta().ManganeseSulfate().ZincSulfate().CopperSulfate().BoricAcid().SodiumMolybdate()
        .Build();

    /// <summary>
    /// The quick start in the README, with the weights printed there.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_TheReadmeQuickStart()
    {
        RecipeResult result = RecipeFinder.Find(new RecipeRequest
        {
            Target = NpkTools.CreateTargetParser().Parse(
                "N=150 P=50 K=210 Ca=160 Mg=50 Fe=1.4 Mn=0.55 Zn=0.33 B=0.33 Cu=0.05 Mo=0.05 L=100"),
            Fertilizers = UsualShelf(),
        });

        Recipe recipe = result.Recipes[0];
        recipe.Status.Should().Be(RecipeStatus.Exact);
        recipe.Warnings.Should().BeEmpty();
        recipe.InTank.Sulfur.Value.Should().BeApproximately(104.4, 0.05);
        recipe.InTank.EstimateConductivity().MilliSiemensPerCm.Should().BeApproximately(1.97, 0.005);

        recipe.Mix.ToDictionary(salt => salt.CatalogueId!, salt => Math.Round(salt.Weight.Value, 3)).Should().Equal(
            new Dictionary<string, double>
            {
                ["calcium-nitrate-greenhouse"] = 84.210,
                ["magnesium-sulfate"] = 33.572,
                ["monopotassium-phosphate"] = 21.967,
                ["potassium-sulfate"] = 32.732,
                ["magnesium-nitrate"] = 17.823,
                ["iron-edta"] = 1.056,
                ["manganese-sulfate"] = 0.169,
                ["zinc-sulfate"] = 0.091,
                ["copper-sulfate"] = 0.020,
                ["boric-acid"] = 0.189,
                ["sodium-molybdate"] = 0.013,
            });
    }

    /// <summary>
    /// What the README says about asking for no sulfur there: no sulfates, so no manganese, zinc or copper either. The
    /// warnings are silent about it, the list of what is unsupplied is not.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_TheReadmeQuickStart_WithZeroSulfurLosesThreeMicronutrients()
    {
        IReadOnlyList<Fertilizer> shelf = UsualShelf();
        shelf.Count(salt => salt.Sulfur.Value > 0).Should().Be(5);

        RecipeResult result = RecipeFinder.Find(new RecipeRequest
        {
            Target = NpkTools.CreateTargetParser().Parse($"{TargetPreset.Starter.Elements} S=0 L=100"),
            Fertilizers = shelf,
        });
        result.Unsupplied.Should().BeEquivalentTo("Mn", "Zn", "Cu");

        Recipe recipe = result.Recipes[0];
        recipe.Status.Should().Be(RecipeStatus.Approximate);
        recipe.Warnings.Should().BeEmpty();
        recipe.InTank.Sulfur.Value.Should().Be(0);
        recipe.Elements.Where(element => element.Target > 0 && element.Actual == 0).Select(element => element.Element)
            .Should().BeEquivalentTo("Mn", "Zn", "Cu");
    }

    /// <summary>
    /// Every ready-made target comes out exactly, from ordinary bags in pure water.
    /// </summary>
    /// <remarks>
    /// Checked on what the weights give rather than on the status alone, within a tenth of a percent.
    /// </remarks>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_AReadyMadeTarget()
    {
        foreach (TargetPreset preset in TargetPreset.All)
        {
            RecipeResult result = RecipeFinder.Find(new RecipeRequest
            {
                Target = NpkTools.CreateTargetParser().Parse($"{preset.Elements} L=100"),
                Fertilizers = UsualShelf(),
            });

            Recipe recipe = result.Recipes[0];
            recipe.Status.Should().Be(RecipeStatus.Exact, because: preset.Id);
            recipe.Warnings.Should().BeEmpty(because: preset.Id);

            Ppm inTank = NpkTools.CreatePpmCalculator().CalculatePpm(recipe.Mix, recipe.Mix.WaterLiters);
            PpmTarget target = NpkTools.CreateTargetParser().Parse(preset.Elements);
            foreach ((double actual, double asked) in new[]
                     {
                         (inTank.Nitrogen.Value, target.N.Value), (inTank.Phosphorus.Value, target.P.Value),
                         (inTank.Potassium.Value, target.K.Value), (inTank.Calcium.Value, target.Ca.Value),
                         (inTank.Magnesium.Value, target.Mg.Value), (inTank.Iron.Value, target.Fe.Value),
                         (inTank.Manganese.Value, target.Mn.Value), (inTank.Zinc.Value, target.Zn.Value),
                         (inTank.Boron.Value, target.B.Value), (inTank.Copper.Value, target.Cu.Value),
                         (inTank.Molybdenum.Value, target.Mo.Value),
                     })
            {
                asked.Should().BePositive(because: $"{preset.Id} names every nutrient a plant dies without, but sulfur");
                actual.Should().BeApproximately(asked, asked * 0.001, because: preset.Id);
            }
        }
    }

    /// <summary>
    /// What the water already supplies comes off the target before the optimizer sees it.
    /// </summary>
    /// <remarks>
    /// The number that matters here is the one that shrinks: a target of 160 ppm calcium against water
    /// that already carries 60 leaves 100 for the salts. Every calculator that ignores this overdoses
    /// calcium on hard water by exactly the amount the water brought.
    /// </remarks>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_SourceWaterComesOffTheTarget()
    {
        PpmTarget target = NpkTools.CreateTargetParser().Parse("N=150 K=210 Ca=160 Mg=50 S=65 L=100");
        WaterProfile water = new WaterProfileBuilder().AddCa(60).AddMg(12).Build();

        WaterAdjustedTarget adjusted = target.AdjustFor(water);

        adjusted.Target.Ca.Value.Should().BeApproximately(100, 1e-9);
        adjusted.Target.Mg.Value.Should().BeApproximately(38, 1e-9);
        adjusted.Excesses.Should().BeEmpty(because: "the water supplies less than the target of each");
    }

    /// <summary>
    /// Water that oversupplies an element is reported rather than silently ignored.
    /// </summary>
    /// <remarks>
    /// Fertilizer only adds. No recipe can bring calcium down once the water carries more than the
    /// target, so the useful behaviour is to say which element and by how much.
    /// </remarks>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_WaterThatOversuppliesIsReported()
    {
        PpmTarget target = NpkTools.CreateTargetParser().Parse("N=150 K=210 Ca=100 L=100");
        WaterProfile hardWater = new WaterProfileBuilder().AddCa(160).Build();

        WaterAdjustedTarget adjusted = target.AdjustFor(hardWater);

        NutrientExcess excess = adjusted.Excesses.Should().ContainSingle().Subject;
        excess.Element.Should().Be("Ca");
        excess.InWater.Should().BeApproximately(160, 1e-9);
        excess.Target.Should().BeApproximately(100, 1e-9);
        excess.Overshoot.Should().BeApproximately(60, 1e-9);
    }

    /// <summary>
    /// A shelf that cannot reach the target still gives a recipe, with the miss spread and stated.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_TheClosestRecipeWhenTheTargetIsOutOfReach()
    {
        Fertilizer[] shelf =
        [
            new FertilizerBuilder().AddName("Calcium nitrate, greenhouse grade").AddType(ConcentrateType.A)
                .AddNo3(14.4).AddNh4(1.1).AddCaNonChelated(19).Build(),
            new FertilizerBuilder().AddName("Potassium Nitrate").AddType(ConcentrateType.A)
                .AddNo3(13.85).AddK(38.67).Build(),
            new FertilizerBuilder().AddName("Magnesium Sulfate Heptahydrate").AddType(ConcentrateType.B)
                .AddMgNonChelated(9.86).AddS(13.01).Build(),
            new FertilizerBuilder().AddName("Monopotassium Phosphate").AddType(ConcentrateType.B)
                .AddP(22.76).AddK(28.73).Build(),
            new FertilizerBuilder().AddName("EDTA Fe13%").AddType(ConcentrateType.A)
                .AddFeEdta(13.26).Build(),
        ];

        RecipeResult result = RecipeFinder.Find(new RecipeRequest
        {
            Target = NpkTools.CreateTargetParser().Parse("N=150 P=50 K=210 Ca=160 Mg=50 Fe=2 L=100"),
            Fertilizers = shelf,
        });

        Recipe recipe = result.Recipes[0];
        recipe.Status.Should().Be(RecipeStatus.Approximate);
        recipe.WorstDeviation.Should().BeApproximately(0.088, 0.0005);

        double? Deviation(string element) => recipe.Elements.Single(e => e.Element == element).Deviation;
        Deviation("N").Should().BeApproximately(0.088, 0.0005);
        Deviation("P").Should().BeApproximately(0.088, 0.0005);
        Deviation("K").Should().BeApproximately(-0.088, 0.0005);
        Deviation("Ca").Should().BeApproximately(-0.088, 0.0005);
        Deviation("Mg").Should().BeApproximately(0, 0.0005);
        Deviation("Fe").Should().BeApproximately(0, 0.0005);
        Deviation("S").Should().BeNull();
    }

    /// <summary>
    /// A shelf of your own salts instead of the preset catalogue.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_YourOwnShelf()
    {
        Fertilizer[] shelf =
        [
            new FertilizerBuilder().AddName("Calcium Nitrate Tetrahydrate").AddType(ConcentrateType.A)
                .AddNo3(11.86).AddCaNonChelated(16.97).Build(),
            new FertilizerBuilder().AddName("Potassium Nitrate").AddType(ConcentrateType.A)
                .AddNo3(13.85).AddK(38.67).Build(),
            new FertilizerBuilder().AddName("Magnesium Sulfate Heptahydrate").AddType(ConcentrateType.B)
                .AddMgNonChelated(9.86).AddS(13.01).Build(),
            new FertilizerBuilder().AddName("Monopotassium Phosphate").AddType(ConcentrateType.B)
                .AddP(22.76).AddK(28.73).Build(),
            new FertilizerBuilder().AddName("Potassium Sulfate").AddType(ConcentrateType.B)
                .AddK(44.87).AddS(18.4).Build(),
            new FertilizerBuilder().AddName("Ammonium Nitrate").AddType(ConcentrateType.A)
                .AddNo3(17.5).AddNh4(17.5).Build(),
        ];

        PpmTarget target = NpkTools.CreateTargetParser().Parse("N=150 P=50 K=210 Ca=160 Mg=50 L=100");

        Solutions Recipes(int salts, PpmTarget wanted) =>
            NpkTools.CreateOptimizationService(shelf[..salts]).FindMacroSolutions(wanted);

        Recipes(4, target).Should().BeEmpty();
        Recipes(5, target).Should().HaveCount(1);
        Recipes(6, target).Should().HaveCount(2);
        Recipes(6, target)[0].Select(salt => salt.Name.Value).Should().BeSubsetOf(shelf.Select(s => s.Name.Value));

        Recipes(6, NpkTools.CreateTargetParser().Parse("N=150 P=50 K=210 Ca=160 Mg=50 S=65 L=100"))
            .Should().BeEmpty(because: "the sixth figure asks for more than six bags can balance");
    }

    /// <summary>
    /// The shelf of six salts in <c>docs/guide.md</c>, which has more than one recipe only while sulfur is left out.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_TheReadmeOwnShelf()
    {
        IReadOnlyList<Fertilizer> shelf = new FertilizerCollectionBuilder()
            .CalciumNitrateGreenhouse().PotassiumNitrate().MagnesiumSulfate().Mkp().Sop().Mag()
            .Build();
        IPpmTargetParser parser = NpkTools.CreateTargetParser();
        IFertilizerOptimizationService service = NpkTools.CreateOptimizationService(shelf);

        service.FindMacroSolutions(parser.Parse("N=150 P=50 K=200 Ca=100 Mg=50 L=100")).Should().HaveCount(2);
        service.FindMacroSolutions(parser.Parse("N=150 P=50 K=200 Ca=100 Mg=50 S=60 L=100")).Should().BeEmpty();
    }

    /// <summary>
    /// The table in <c>docs/guide.md</c> of which salt brought what.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_TheReadmeBreakdown()
    {
        PpmTarget target = NpkTools.CreateTargetParser().Parse("N=150 P=50 K=200 Ca=100 Mg=50 L=100");
        Solution mix = NpkTools.CreateOptimizationService().FindMacroSolutions(target)[0];

        mix.Breakdown(NpkTools.CreatePpmCalculator()).ToDictionary(
            part => part.Fertilizer.CatalogueId!,
            part => string.Join(' ', new[]
            {
                part.Fertilizer.Weight.Value, part.Contribution.Nitrogen.Value, part.Contribution.Phosphorus.Value,
                part.Contribution.Potassium.Value, part.Contribution.Calcium.Value, part.Contribution.Magnesium.Value,
                part.Contribution.Sulfur.Value,
            }.Select(value => value.ToString("F1", CultureInfo.InvariantCulture)))).Should().Equal(
            new Dictionary<string, string>
            {
                ["calcium-nitrate-pure"] = "58.9 69.9 0.0 0.0 100.0 0.0 0.0",
                ["potassium-nitrate"] = "35.4 49.0 0.0 136.9 0.0 0.0 0.0",
                ["magnesium-sulfate"] = "23.4 0.0 0.0 0.0 0.0 23.0 30.4",
                ["monopotassium-phosphate"] = "22.0 0.0 50.0 63.1 0.0 0.0 0.0",
                ["magnesium-nitrate"] = "28.4 31.1 0.0 0.0 0.0 27.0 0.0",
            });
    }

    /// <summary>
    /// A salt described by its chemical formula, with the percentages derived rather than typed.
    /// </summary>
    /// <remarks>
    /// This is the safe way in, and the reason is the oxide convention: a bag quotes P₂O₅ and K₂O, and a
    /// figure copied straight off it overstates phosphorus by 2.29×. A formula cannot make that mistake.
    /// </remarks>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_ASaltFromItsFormula()
    {
        ChemicalFormula.TryParse("KNO3", out ChemicalFormula? formula, out FormulaProblem? problem)
            .Should().BeTrue(because: problem?.Message);

        formula!.MolarMass.Should().BeApproximately(101.1, 0.1);
        formula.PercentOf("K").Should().BeApproximately(38.67, 0.05);
        formula.NitratePercent.Should().BeApproximately(13.85, 0.05);

        FormulaComposition.TryCreate("Shop KNO3", "KNO3", ConcentrateType.A, out Fertilizer? salt, out _)
            .Should().BeTrue();
        salt!.Name.Value.Should().Be("Shop KNO3");
    }

    /// <summary>
    /// A formula that cannot be read says which failure it is, not just that it failed.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_AFormulaThatCannotBeRead()
    {
        ChemicalFormula.TryParse("KNO3!", out _, out FormulaProblem? problem).Should().BeFalse();

        problem!.Kind.Should().Be(FormulaProblemKind.UnexpectedCharacter);
        problem.Value.Should().Be("!");
        problem.Position.Should().Be(5);
    }

    /// <summary>
    /// Judging a recipe rather than only computing it: what is actually in the tank, and what a meter
    /// will say about it.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_JudgeTheMix()
    {
        PpmTarget target = NpkTools.CreateTargetParser().Parse("N=150 P=50 K=210 Ca=160 Mg=50 S=65 L=100");
        Solution recipe = NpkTools.CreateOptimizationService().FindMacroSolutions(target)[0];

        Ppm inTank = NpkTools.CreatePpmCalculator().CalculatePpm(recipe, recipe.WaterLiters);

        inTank.Nitrogen.Value.Should().BeApproximately(150, 1.5, because: "within 1%, which is finer than a kitchen scale");

        ConductivityEstimate ec = inTank.EstimateConductivity();
        ec.MilliSiemensPerCm.Should().BeInRange(1.0, 3.0);
        ec.IsWithinValidatedRange.Should().BeTrue(because: "an ordinary feed is inside the range the model was checked against");

        // A TDS meter is a conductivity meter with a multiplier chosen by its manufacturer.
        ec.AsTdsPpm().Should().BeApproximately(ec.MicroSiemensPerCm * 0.5, 1);
    }

    /// <summary>
    /// The acid a water's alkalinity needs, from the carbonate equilibrium rather than a rule of thumb.
    /// </summary>
    /// <remarks>
    /// The figure worth noticing is that the dose is less than the alkalinity. Neutralising all of it
    /// would take the water past the target pH; the rule of thumb overstates the dose by about a quarter.
    /// </remarks>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_HowMuchAcid()
    {
        AcidPlan plan = AcidDose.Calculate(
            alkalinityMilliequivalentsPerLiter: 3,
            waterPh: 7.6,
            targetPh: 5.8,
            acid: Acid.Nitric60,
            liters: 100);

        plan.MilliequivalentsPerLiter.Should().BeLessThan(3);
        plan.MilliequivalentsPerLiter.Should().BeApproximately(2.3, 0.1);
        plan.Milliliters.Should().BePositive();

        // Nitric acid brings nitrogen with it, and that nitrogen is in the reservoir.
        plan.NutrientSymbol.Should().Be("N");
        plan.NutrientPpm.Should().BePositive();

        plan.RemainingBicarbonate.Should().BeApproximately(0.7, 0.05);
    }

    /// <summary>
    /// A recipe stored as an A/B concentrate, checked for whether it will physically dissolve.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_AsAConcentrate()
    {
        PpmTarget target = NpkTools.CreateTargetParser().Parse("N=150 P=50 K=210 Ca=160 Mg=50 S=65 L=100");
        Solution recipe = NpkTools.CreateOptimizationService().FindMacroSolutions(target)[0];

        ConcentratePlan plan = recipe.AsConcentrate(concentrateLiters: 2);

        plan.DilutionRatio.Should().BeApproximately(50, 1e-9);
        plan.TankA.Components.Should().NotBeEmpty();
        plan.TankB.Components.Should().NotBeEmpty();

        // Calcium is never stored beside sulfate or phosphate: at concentrate strength they precipitate.
        plan.TankA.Components.Should().OnlyContain(c => c.Fertilizer.Type == ConcentrateType.A);
        plan.TankB.Components.Should().OnlyContain(c => c.Fertilizer.Type == ConcentrateType.B);

        plan.MillilitersPerLiter.Should().BeApproximately(20, 1e-9);
        plan.HasWarnings.Should().BeFalse(because: "there is no monocalcium phosphate in this one");
    }

    /// <summary>
    /// A concentrate too strong to dissolve says so, with the two figures behind the sentence.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_AConcentrateThatWillNotDissolve()
    {
        Fertilizer phosphate = new FertilizerBuilder()
            .AddName("Calcium Monobasic Phosphate")
            .AddType(ConcentrateType.B)
            .AddP(23.5).AddCaNonChelated(15.9)
            .AddWeight(20)
            .Build();

        ConcentratePlan plan = new Solution([phosphate], waterLiters: 100).AsConcentrate(concentrateLiters: 0.5);

        ConcentrateWarning warning = plan.Warnings
            .Should().ContainSingle(w => w.Kind == ConcentrateWarningKind.SolubilityExceeded).Subject;

        warning.Actual.Should().BeApproximately(40, 1e-9, because: "20 g in 0.5 L is 40 g/L");
        warning.Allowed.Should().Be(18, because: "that is what the table gives at 20 °C");
    }

    /// <summary>
    /// Four salts that cannot meet the target exactly, and the way out through <c>RangeFactor</c>.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_ALooserSearch()
    {
        Fertilizer[] shelf =
        [
            new FertilizerBuilder().AddName("Calcium Nitrate Tetrahydrate").AddNo3(11.86).AddCaNonChelated(16.97).Build(),
            new FertilizerBuilder().AddName("Potassium Nitrate").AddNo3(13.85).AddK(38.67).Build(),
            new FertilizerBuilder().AddName("Magnesium Sulfate Heptahydrate").AddMgNonChelated(9.86).AddS(13.01).Build(),
            new FertilizerBuilder().AddName("Monopotassium Phosphate").AddP(22.76).AddK(28.73).Build(),
        ];
        PpmTarget target = NpkTools.CreateTargetParser().Parse("N=150 P=50 K=210 Ca=160 Mg=50 L=100");

        Solution? Mix(double rangeFactor) => NpkTools.CreateOptimizer().Optimize(target, shelf, new SolutionFinderSettingsBuilder()
            .AddRangeFactor(rangeFactor).AddN(1).AddP(1).AddK(1).AddCa(1).AddMg(1)
            .Build());

        Mix(1).Should().BeNull();
        Ppm loose = NpkTools.CreatePpmCalculator().CalculatePpm(Mix(0.95)!, 100);
        loose.Nitrogen.Value.Should().BeInRange(142.5, 157.5);
        loose.Calcium.Value.Should().BeApproximately(152, 0.1, because: "the lightest mix sits at the lower end");

        // Without a precision an element is free, whatever the target says.
        Solution free = NpkTools.CreateOptimizer().Optimize(target, shelf, new SolutionFinderSettingsBuilder().AddN(1).AddMg(1).Build())!;
        NpkTools.CreatePpmCalculator().CalculatePpm(free, 100).Calcium.Value.Should().Be(0);
    }

    /// <summary>
    /// The tables of <c>docs/guide.md</c> about source water, ignored and deducted.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_TheGuideSourceWater()
    {
        IFertilizerOptimizationService optimizer = NpkTools.CreateOptimizationService();
        PpmTarget target = NpkTools.CreateTargetParser().Parse("N=150 P=50 K=200 Ca=100 Mg=50 S=60 L=100");
        WaterProfile tap = new WaterProfileBuilder().AddCa(45).AddMg(15).AddS(20).AddNa(25).AddCl(30).AddNitrate(6).Build();

        double[] InReservoir(PpmTarget wanted)
        {
            Solution mix = optimizer.FindMacroSolutions(wanted)[0];
            Ppm all = NpkTools.CreatePpmCalculator().CalculatePpm(mix, mix.WaterLiters).Plus(tap);
            return [Math.Round(all.Calcium.Value, 1), Math.Round(all.Magnesium.Value, 1), Math.Round(all.Sulfur.Value, 1)];
        }

        InReservoir(target).Should().Equal(145, 65, 80);
        InReservoir(target.AdjustFor(tap).Target).Should().Equal(100, 50, 60);
    }

    /// <summary>
    /// The tables of <c>docs/guide.md</c> about mM, charges and what drives the EC.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_TheGuideChargesAndIons()
    {
        Ppm ppm = new PpmBuilder().AddNitrate(150).AddP(50).AddK(210).AddCa(160).AddMg(50).AddS(65).AddLiters(100).Build();

        MolarProfile mM = ppm.AsMillimolar();
        Rounded(2, mM.Nitrate, mM.Phosphorus, mM.Potassium, mM.Calcium, mM.Magnesium, mM.Sulfur)
            .Should().Equal(10.71, 1.61, 5.37, 3.99, 2.06, 2.03);

        IonBalance ions = ppm.IonBalance();
        Rounded(2, ions.Nitrate, ions.Phosphate, ions.Potassium, ions.Calcium, ions.Magnesium, ions.Sulfate)
            .Should().Equal(10.71, 1.61, 5.37, 7.98, 4.11, 4.05);
        Rounded(2, ions.Cations, ions.Anions, ions.Total).Should().Equal(17.47, 16.38, 33.85);

        ConductivityEstimate ec = ppm.EstimateConductivity();
        ec.AsTdsPpm(500).Should().BeApproximately(908, 0.5);
        Rounded(0, ec.Nitrate, ec.Calcium, ec.Potassium, ec.Sulfate, ec.Magnesium, ec.Phosphate)
            .Should().Equal(765, 475, 395, 324, 218, 58);

        // A gram of each preset macro salt in a litre: all but three are neutral.
        NpkTools.CreateBundleRepository().Macro().SelectMany(bundle => bundle).DistinctBy(salt => salt.CatalogueId)
            .ToDictionary(salt => salt.CatalogueId!, salt => Math.Round(
                NpkTools.CreatePpmCalculator().CalculatePpm([salt.With(new FertilizerWeight(1))], 1).IonBalance().AcidEquivalents, 2))
            .Where(salt => salt.Value != 0).Should().BeEquivalentTo(new Dictionary<string, double>
            {
                ["phosphoric-acid-100"] = 10.20,
                ["dipotassium-phosphate"] = -5.74,
                ["urea-phosphate"] = 6.33,
            });
    }

    /// <summary>
    /// One reservoir through <c>docs/guide.md</c>: the water, the mix for it, what the meter shows, and the same mix as a
    /// concentrate.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_TheGuideReservoir()
    {
        WaterProfile tap = new WaterProfileBuilder().AddCa(45).AddMg(12).AddS(18).AddNa(20).AddCl(25).Build();
        double bicarbonate = tap.EstimatedAlkalinity();
        Rounded(0, bicarbonate * 61, bicarbonate * 50, tap.EstimateConductivity().MicroSiemensPerCm,
            tap.AsPpm().EstimateConductivity().MicroSiemensPerCm).Should().Equal(139, 114, 454, 319);

        PpmTarget target = NpkTools.CreateTargetParser().Parse("N=150 P=50 K=210 Ca=160 Mg=50 S=65 L=100");
        Solution mix = NpkTools.CreateOptimizationService().FindMacroSolutions(target.AdjustFor(tap).Target)[0];
        mix.ToDictionary(salt => salt.CatalogueId!, salt => Math.Round(salt.Weight.Value, 2)).Should().Equal(
            new Dictionary<string, double>
            {
                ["calcium-nitrate-pure"] = 67.76,
                ["potassium-nitrate"] = 37.98,
                ["magnesium-sulfate"] = 36.13,
                ["ammonium-nitrate"] = 4.08,
                ["monopotassium-phosphate"] = 21.97,
                ["magnesium-nitrate"] = 2.50,
            });

        Ppm salts = NpkTools.CreatePpmCalculator().CalculatePpm(mix, mix.WaterLiters);
        Ppm tank = salts.Plus(tap);
        Rounded(2, salts.EstimateConductivity().MilliSiemensPerCm, tank.EstimateConductivity().MilliSiemensPerCm,
            tank.EstimateConductivity(bicarbonate).MilliSiemensPerCm).Should().Equal(1.61, 1.89, 1.97);

        ConcentratePlan plan = mix.AsConcentrate(concentrateLiters: 1);
        Rounded(1, plan.DilutionRatio, plan.MillilitersPerLiter, plan.TankA.TotalGramsPerLiter, plan.TankB.TotalGramsPerLiter)
            .Should().Equal(100, 10, 112.3, 58.1);
        plan.HasWarnings.Should().BeFalse();
    }

    /// <summary>
    /// What a shelf cannot do, and the figure for a salt that the solubility table does not have, from <c>docs/guide.md</c>.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_TheGuideShelfAndSolubility()
    {
        Fertilizer own = new FertilizerBuilder().AddName("My Own Salt").AddType(ConcentrateType.A).AddNo3(14).AddCaNonChelated(17).Build();
        Fertilizer tableSalt = new FertilizerBuilder().AddName("Table salt").AddNa(39.3).AddCl(60.7).Build();
        CustomFertilizerBundleRepository bundles = NpkTools.CreateBundleRepository(
            [own, tableSalt, .. new FertilizerCollectionBuilder().PotassiumNitrate().Mkp().Sop().Build()]);

        bundles.MacroGeneration.IsComplete.Should().BeFalse();
        bundles.MacroGeneration.UncoveredElements.Should().Equal("Mg");
        bundles.UnusableSalts.Should().Equal("Table salt");
        bundles.Macro()[0].Except(bundles.Macro()[^1]).Should().ContainSingle();

        Solution mix = new([own.With(new FertilizerWeight(400))], waterLiters: 100);
        mix.AsConcentrate(concentrateLiters: 1).UnknownSolubility.Should().Equal("My Own Salt");
        SolubilityTable table = SolubilityTable.Default.With("My Own Salt", gramsPerLiterAt20C: 320);
        ConcentratePlan plan = mix.AsConcentrate(concentrateLiters: 1, table);
        plan.ExceedsSolubility.Should().BeTrue();
        plan.MaxDilutionRatio.Should().BeApproximately(80, 1e-9);

        new FertilizerCollectionBuilder().All().Build().Count(salt => SolubilityTable.Default.Limit(salt.Name.Value) is not null)
            .Should().Be(24);
    }

    /// <summary>
    /// The feed in <c>docs/api-reference.md</c>, copied from its label, and the file of <c>docs/fertilizer-format.md</c>.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void Example_ABagByItsLabel()
    {
        FertilizerDefinition feed = new()
        {
            Id = "tomato-feed",
            Name = "Tomato feed",
            Label =
            [
                new("N-NO3", LabelBasis.Element, 4),
                new("P", LabelBasis.Oxide, 18),
                new("K", LabelBasis.Oxide, 38),
                new("Fe", LabelBasis.Element, 0.4, "DTPA"),
            ],
        };

        feed.Check().Should().NotContain(problem => problem.IsError);
        feed.ToFertilizer().Phosphorus.Value.Should().BeApproximately(7.86, 0.01);

        FertilizerFile file = FertilizerCatalog.Read(FertilizerCatalog.Write([feed]));
        file.HasErrors.Should().BeFalse();
        FertilizerCatalog.ToFertilizers(file.Items).Should().ContainSingle().Which.Potassium.Value.Should().BeApproximately(31.55, 0.01);
    }

    private static double[] Rounded(int digits, params double[] values) => [.. values.Select(value => Math.Round(value, digits))];
}
