using AwesomeAssertions;
using SYT.NPKTools.Fertilizers;
using SYT.NPKTools.Nutrients;
using SYT.NPKTools.Optimization;
using SYT.NPKTools.Recipes;
using Xunit;

namespace SYT.NPKTools.Tests;

/// <summary>
/// The recipe search: one problem for macro and micro, solved in four steps — the largest miss among N, P, K, Ca and
/// Mg, then the sum of the misses, then sulfur, then the weight.
/// </summary>
/// <remarks>
/// The expected grams and percentages for the four bags and the complete feed come from the prototype in Python with
/// HiGHS, not from this code. <c>RecipeFinderEquivalenceTests</c> checks every step against OR-Tools.
/// </remarks>
public class RecipeFinderTests
{
    // YaraLiva Calcinit, the ordinary greenhouse bag: 14.4 % nitrate N, 1.1 % ammonium N, 19 % Ca.
    private static readonly Fertilizer CalciumNitrateBag = new FertilizerBuilder()
        .AddName("Calcium nitrate, greenhouse grade").AddType(ConcentrateType.A)
        .AddNo3(14.4).AddNh4(1.1).AddCaNonChelated(19).Build();

    // MasterBlend 4-18-38, from its label: 18 % P2O5 and 38 % K2O as elements, and the micronutrients as printed.
    // https://customhydronutrients.com/MasterBlend-4-18-38-Tomato-Formula-25-lb_p_23694.html
    private static readonly Fertilizer CompleteFeed = new FertilizerBuilder()
        .AddName("4-18-38").AddType(ConcentrateType.B)
        .AddNo3(4).AddP(18 * 0.43642).AddK(38 * 0.83013).AddMgNonChelated(0.3)
        .AddFeDtpa(0.4).AddMnEdta(0.2).AddZnEdta(0.05).AddCuEdta(0.05).AddB(0.2).AddMo(0.01).Build();

    private static readonly IReadOnlyList<Fertilizer> FourBags =
        [CalciumNitrateBag, .. new FertilizerCollectionBuilder().PotassiumNitrate().Mkp().MagnesiumSulfate().Build()];

    private static readonly IReadOnlyList<Fertilizer> SixSalts =
        [.. FourBags, .. new FertilizerCollectionBuilder().Sop().Mag().Build()];

    private const string Start = "N=150 P=50 K=210 Ca=160 Mg=50 L=100";

    private static RecipeResult Find(string target, IReadOnlyList<Fertilizer> shelf, WaterProfile? water = null) =>
        RecipeFinder.Find(new RecipeRequest
        {
            Target = new PpmTargetParser().Parse(target),
            Fertilizers = shelf,
            Water = water ?? WaterProfile.Pure,
        });

    private static double Deviation(Recipe recipe, string element) =>
        recipe.Elements.Single(e => e.Element == element).Deviation!.Value;

    private static double Actual(Recipe recipe, string element) =>
        recipe.Elements.Single(e => e.Element == element).Actual;

    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WhenTheShelfReachesTheTarget_IsExact()
    {
        RecipeResult result = Find(Start, SixSalts);

        result.Outcome.Should().Be(RecipeOutcome.Found);
        result.Unsupplied.Should().BeEmpty();
        result.Recipes[0].Status.Should().Be(RecipeStatus.Exact);
        result.Recipes[0].InTank.Nitrogen.Value.Should().BeApproximately(150, 0.01);
        result.Recipes[0].InTank.Calcium.Value.Should().BeApproximately(160, 0.01);
        result.Recipes[0].Mix.WaterLiters.Should().Be(100);
    }

    /// <summary>
    /// Four bags cannot reach the target. The miss is spread over four elements rather than left on one: minimising
    /// the sum alone would put all of it, 22 %, on nitrogen.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WhenTheShelfCannotReachTheTarget_SpreadsTheMiss()
    {
        Recipe recipe = Find(Start, FourBags).Recipes.Should().ContainSingle().Subject;

        recipe.Status.Should().Be(RecipeStatus.Approximate);
        recipe.WorstDeviation.Should().BeApproximately(0.088, 0.0005);
        Deviation(recipe, "N").Should().BeApproximately(0.088, 0.0005);
        Deviation(recipe, "P").Should().BeApproximately(0.088, 0.0005);
        Deviation(recipe, "K").Should().BeApproximately(-0.088, 0.0005);
        Deviation(recipe, "Ca").Should().BeApproximately(-0.088, 0.0005);
        Deviation(recipe, "Mg").Should().BeApproximately(0, 0.0005);
    }

    /// <summary>
    /// The micronutrient fields used to change nothing. Iron asked for is iron in the recipe.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WithIronInTheTarget_DosesIronInTheSameRecipe()
    {
        RecipeResult result = Find(Start + " Fe=2 B=0.3", [.. SixSalts, .. new FertilizerCollectionBuilder().IronEdta().BoricAcid().Build()]);

        result.Recipes[0].Status.Should().Be(RecipeStatus.Exact);
        result.Recipes[0].InTank.Iron.Value.Should().BeApproximately(2, 0.001);
        result.Recipes[0].InTank.Boron.Value.Should().BeApproximately(0.3, 0.001);
        result.Recipes[0].InTank.Nitrogen.Value.Should().BeApproximately(150, 0.01);
    }

    /// <summary>
    /// A complete feed takes part whole: it is dosed for its phosphorus and potassium, and the micronutrients that
    /// come with it are counted and reported, asked for or not.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WithACompleteFeed_CountsEverythingInTheBag()
    {
        Fertilizer[] shelf = [CompleteFeed, CalciumNitrateBag, .. new FertilizerCollectionBuilder().MagnesiumSulfate().Build()];

        Recipe recipe = Find(Start + " Fe=2 Cu=0.05", shelf).Recipes.Should().ContainSingle().Subject;

        double feed = recipe.Mix.Single(salt => salt.Name.Value == "4-18-38").Weight.Value;
        feed.Should().BeApproximately(65.1, 0.1);
        Deviation(recipe, "Fe").Should().BeApproximately(0.302, 0.002);
        Actual(recipe, "Cu").Should().BeApproximately(feed * 0.05 / 10, 1e-6);
        Deviation(recipe, "Cu").Should().BeApproximately(5.51, 0.01);
        recipe.WorstDeviation.Should().Be(Deviation(recipe, "Cu"));

        RecipeElement boron = recipe.Elements.Single(e => e.Element == "B");
        boron.Target.Should().BeNull();
        boron.Deviation.Should().BeNull();
        boron.Actual.Should().BeApproximately(feed * 0.2 / 10, 1e-6);
    }

    /// <summary>
    /// Left out, sulfur is whatever the best mix brings. Named, it is approached without giving up any of the
    /// others. Zero is a demand for none.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_SulfurUnsetSetAndZero_AreThreeDifferentRequests()
    {
        IReadOnlyList<Fertilizer> shelf = [.. SixSalts, .. new FertilizerCollectionBuilder().Dkp().PhosphoricAcid().Build()];

        Recipe unset = Find(Start, shelf).Recipes[0];
        Recipe set = Find(Start + " S=90", shelf).Recipes[0];
        Recipe zero = Find(Start + " S=0", shelf).Recipes[0];

        unset.Status.Should().Be(RecipeStatus.Exact);
        unset.Elements.Single(e => e.Element == "S").Target.Should().BeNull();
        Actual(unset, "S").Should().NotBeApproximately(90, 0.5);

        set.Status.Should().Be(RecipeStatus.Exact);
        Actual(set, "S").Should().BeApproximately(90, 0.01);

        zero.InTank.Sulfur.Value.Should().Be(0);
        zero.Mix.Should().NotContain(salt => salt.Sulfur.Value > 0);
        zero.Elements.Should().Contain(e => e.Element == "S" && e.Target == 0 && e.Deviation == null);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Find_SulfurThatWouldCostAnotherElement_IsLeftShort()
    {
        Recipe free = Find(Start, FourBags).Recipes[0];
        Recipe asked = Find(Start + " S=120", FourBags).Recipes[0];

        foreach (string element in new[] { "N", "P", "K", "Ca", "Mg" })
        {
            Deviation(asked, element).Should().BeApproximately(Deviation(free, element), 1e-4);
        }

        Deviation(asked, "S").Should().BeLessThan(-0.4);
        asked.WorstDeviation.Should().BeGreaterThan(0.4, because: "a missed sulfur target is not hidden");
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WaterAndAcid_CountTowardsTheTarget()
    {
        WaterProfile water = WaterPreset.CalciumBicarbonateModerate.ToProfile();
        AcidPlan acid = AcidDose.Calculate(water.EstimatedAlkalinity(), 7.6, 5.8, Acid.Nitric60, 100);

        Recipe recipe = RecipeFinder.Find(new RecipeRequest
        {
            Target = new PpmTargetParser().Parse(Start),
            Fertilizers = SixSalts,
            Water = water,
            Acid = acid,
        }).Recipes[0];

        recipe.Status.Should().Be(RecipeStatus.Exact);
        Ppm fromSalts = new PpmCalculationService().CalculatePpm(recipe.Mix, 100);
        fromSalts.Calcium.Value.Should().BeApproximately(160 - 55, 0.01);
        fromSalts.Nitrogen.Value.Should().BeApproximately(150 - 3 - acid.NutrientPpm, 0.01);
        recipe.InTank.Nitrogen.Value.Should().BeApproximately(150, 0.01);
        recipe.InTank.Sodium.Value.Should().BeApproximately(16, 1e-9);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WhenTheWaterCoversTheTarget_SaysNothingToAdd()
    {
        WaterProfile water = new WaterProfileBuilder().AddCa(300).AddMg(30).Build();

        RecipeResult result = Find("Ca=80 Mg=30", SixSalts, water);

        result.Outcome.Should().Be(RecipeOutcome.NothingToAdd);
        result.Recipes.Should().BeEmpty();
        result.Unsupplied.Should().BeEmpty();
        result.InWater.Should().Equal(new RecipeElement("Ca", 80, 300), new RecipeElement("Mg", 30, 30));
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WhenNothingOnTheShelfHelps_IsImpossibleAndSaysWhatIsMissing()
    {
        RecipeResult result = Find("Ca=80 Mg=30", new FertilizerCollectionBuilder().PotassiumNitrate().Mkp().Build());

        result.Outcome.Should().Be(RecipeOutcome.Impossible);
        result.Unsupplied.Should().Equal("Ca", "Mg");
        Find("N=10", []).Outcome.Should().Be(RecipeOutcome.Impossible);
    }

    /// <summary>
    /// The nitrogen in the water is already far over and potassium nitrate would add more of it than it mends of the
    /// potassium. That is not "nothing to add": the potassium is still short.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WhenTheOnlySaltDoesMoreHarmThanGood_IsImpossibleRatherThanNothingToAdd()
    {
        WaterProfile water = new WaterProfileBuilder().AddNitrate(30).Build();

        RecipeResult result = Find("N=10 K=200", new FertilizerCollectionBuilder().PotassiumNitrate().Build(), water);

        result.Outcome.Should().Be(RecipeOutcome.Impossible);
        result.Unsupplied.Should().BeEmpty();
        result.OutOfReach.Should().Equal("K");
    }

    /// <summary>
    /// An element nothing supplies misses by 100 % whatever is mixed. It must not switch off the balancing of the
    /// rest, which it would if it set the largest miss.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WithoutAMagnesiumSource_StillBalancesTheRest()
    {
        RecipeResult result = Find(Start, [.. FourBags.Where(salt => salt.Magnesium.Value == 0)]);

        result.Unsupplied.Should().Equal("Mg");
        Recipe recipe = result.Recipes.Should().ContainSingle().Subject;
        Deviation(recipe, "Mg").Should().Be(-1);
        Deviation(recipe, "N").Should().BeApproximately(0.088, 0.0005);
        Deviation(recipe, "K").Should().BeApproximately(-0.088, 0.0005);
    }

    /// <summary>
    /// The label of 4-18-38 names 0.3 % of magnesium. Without magnesium sulfate that trace is the only source, and
    /// chasing it used to pour in feed until phosphorus and potassium were nearly double: 122.6 g for 3.7 ppm. The
    /// expected figures are those of the same shelf with no magnesium in the feed at all.
    /// </summary>
    [Theory]
    [InlineData(0)]     // pure water
    [InlineData(40)]    // most of the magnesium is in the water: what counts is the part still missing
    [Trait("Category", "Unit")]
    public void Find_WithOnlyATraceOfMagnesium_DoesNotChaseItWithTheFeed(double magnesiumInWater)
    {
        Fertilizer[] shelf = [CompleteFeed, CalciumNitrateBag, .. new FertilizerCollectionBuilder().PotassiumNitrate().Mkp().Build()];

        RecipeResult result = Find(Start, shelf, new WaterProfileBuilder().AddMg(magnesiumInWater).Build());

        Recipe recipe = result.Recipes.Should().ContainSingle().Subject;
        recipe.Mix.Single(salt => salt.Name.Value == "4-18-38").Weight.Value.Should().BeApproximately(64.98, 0.01);
        Deviation(recipe, "N").Should().BeApproximately(0.0232, 0.0001);
        Deviation(recipe, "P").Should().BeApproximately(0.0232, 0.0001);
        Deviation(recipe, "K").Should().BeApproximately(-0.0232, 0.0001);
        Deviation(recipe, "Ca").Should().BeApproximately(-0.0232, 0.0001);
        Actual(recipe, "Mg").Should().BeApproximately(magnesiumInWater + 1.949, 0.001);
        result.OutOfReach.Should().Equal("Mg");
        result.Unsupplied.Should().BeEmpty();
    }

    /// <summary>
    /// A feed with 6 % of magnesium is a real source of it, and magnesium is balanced with the rest. So is one with
    /// 3 %, though only just: it makes up 55 % of the shortage before phosphorus is as far over.
    /// </summary>
    [Theory]
    [InlineData(6, 0.1339)]
    [InlineData(3, 0.4473)]
    [Trait("Category", "Unit")]
    public void Find_WithARealSourceOfMagnesiumInTheFeed_BalancesIt(double percent, double miss)
    {
        Fertilizer feed = new FertilizerBuilder().AddName("Feed with magnesium")
            .AddNo3(4).AddP(18 * 0.43642).AddK(38 * 0.83013).AddMgNonChelated(percent).Build();

        RecipeResult result = Find(Start, [feed, CalciumNitrateBag, .. new FertilizerCollectionBuilder().PotassiumNitrate().Mkp().Build()]);

        result.OutOfReach.Should().BeEmpty();
        Deviation(result.Recipes[0], "P").Should().BeApproximately(miss, 0.0001);
        Deviation(result.Recipes[0], "Mg").Should().BeApproximately(-miss, 0.0001);
    }

    /// <summary>
    /// The water is 30 % over on magnesium whatever is mixed. That used to let everything else miss by 30 % too:
    /// nitrogen came out 22 % over instead of 8.8 %.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WhenTheWaterIsOverOnOneElement_StillBalancesTheRest()
    {
        RecipeResult result = Find(Start, FourBags, new WaterProfileBuilder().AddMg(65).Build());

        result.OutOfReach.Should().BeEmpty();
        Recipe recipe = result.Recipes.Should().ContainSingle().Subject;
        Deviation(recipe, "Mg").Should().BeApproximately(0.3, 1e-6);
        Deviation(recipe, "N").Should().BeApproximately(0.0876, 0.0001);
        Deviation(recipe, "K").Should().BeApproximately(-0.0876, 0.0001);
    }

    /// <summary>
    /// Every element, its own target, its own source and its own amount in the water, so that one read from
    /// another's place gives a wrong weight.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_AllSixteenElements_AreEachDosedFromTheirOwnSource()
    {
        (string Element, double Target, double Water, double Percent, Func<FertilizerBuilder, double, FertilizerBuilder> Source, Func<Ppm, double> Ppm)[] all =
        [
            ("N", 150, 11, 15, (salt, percent) => salt.AddNo3(percent), ppm => ppm.Nitrogen.Value),
            ("P", 50, 2, 21, (salt, percent) => salt.AddP(percent), ppm => ppm.Phosphorus.Value),
            ("K", 210, 13, 39, (salt, percent) => salt.AddK(percent), ppm => ppm.Potassium.Value),
            ("Ca", 160, 31, 19, (salt, percent) => salt.AddCaNonChelated(percent), ppm => ppm.Calcium.Value),
            ("Mg", 48, 7, 9, (salt, percent) => salt.AddMgNonChelated(percent), ppm => ppm.Magnesium.Value),
            ("S", 65, 17, 18, (salt, percent) => salt.AddS(percent), ppm => ppm.Sulfur.Value),
            ("Fe", 2, 0.3, 11, (salt, percent) => salt.AddFeEdta(percent), ppm => ppm.Iron.Value),
            ("Cu", 0.05, 0.01, 25, (salt, percent) => salt.AddCuEdta(percent), ppm => ppm.Copper.Value),
            ("Mn", 0.5, 0.06, 32, (salt, percent) => salt.AddMnEdta(percent), ppm => ppm.Manganese.Value),
            ("Zn", 0.33, 0.07, 22, (salt, percent) => salt.AddZnEdta(percent), ppm => ppm.Zinc.Value),
            ("B", 0.4, 0.08, 17, (salt, percent) => salt.AddB(percent), ppm => ppm.Boron.Value),
            ("Mo", 0.06, 0.02, 40, (salt, percent) => salt.AddMo(percent), ppm => ppm.Molybdenum.Value),
            ("Si", 14, 5, 12, (salt, percent) => salt.AddSi(percent), ppm => ppm.Silicon.Value),
            ("Se", 0.01, 0.003, 45, (salt, percent) => salt.AddSe(percent), ppm => ppm.Selenium.Value),
            ("Cl", 35, 19, 48, (salt, percent) => salt.AddCl(percent), ppm => ppm.Chlorine.Value),
            ("Na", 28, 23, 27, (salt, percent) => salt.AddNa(percent), ppm => ppm.Sodium.Value),
        ];
        FormattableString target = $"L=100 {string.Join(' ', all.Select(e => FormattableString.Invariant($"{e.Element}={e.Target}")))}";
        double InWater(string element) => all.Single(e => e.Element == element).Water;

        RecipeResult result = Find(
            FormattableString.Invariant(target),
            [.. all.Select(e => e.Source(new FertilizerBuilder().AddName(e.Element), e.Percent).Build())],
            new WaterProfileBuilder()
                .AddNitrate(InWater("N")).AddP(InWater("P")).AddK(InWater("K")).AddCa(InWater("Ca")).AddMg(InWater("Mg"))
                .AddS(InWater("S")).AddFe(InWater("Fe")).AddCu(InWater("Cu")).AddMn(InWater("Mn")).AddZn(InWater("Zn"))
                .AddB(InWater("B")).AddMo(InWater("Mo")).AddSi(InWater("Si")).AddSe(InWater("Se")).AddCl(InWater("Cl"))
                .AddNa(InWater("Na")).Build());

        Recipe recipe = result.Recipes.Should().ContainSingle().Subject;
        Ppm fromSalts = new PpmCalculationService().CalculatePpm(recipe.Mix, 100);
        recipe.Elements.Select(e => e.Element).Should().BeEquivalentTo(all.Select(e => e.Element));
        foreach (var e in all)
        {
            double tolerance = e.Target * Recipe.ExactTolerance;
            recipe.Mix.Single(salt => salt.Name.Value == e.Element).Weight.Value
                .Should().BeApproximately((e.Target - e.Water) * 10 / e.Percent, tolerance * 10 / e.Percent, because: e.Element);
            e.Ppm(fromSalts).Should().BeApproximately(e.Target - e.Water, tolerance, because: e.Element);
            e.Ppm(recipe.InTank).Should().BeApproximately(e.Target, tolerance, because: e.Element);
            recipe.Elements.Single(line => line.Element == e.Element).Target.Should().Be(e.Target, because: e.Element);
            Actual(recipe, e.Element).Should().BeApproximately(e.Target, tolerance, because: e.Element);
            result.InWater.Single(line => line.Element == e.Element).Actual.Should().BeApproximately(e.Water, 1e-12, because: e.Element);
        }
    }

    /// <summary>
    /// Half the magnesium is in the water, so the only sulfur source runs out of room at half its dose. The first
    /// step would allow magnesium to go 8.8 % over, and counted together with the rest sulfur would take it:
    /// 29.80 g and magnesium over. Sulfur waits its turn, and magnesium stays exact.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_SulfurTheFirstStepWouldLeaveRoomFor_StillWaitsForTheOthers()
    {
        Recipe recipe = Find(Start + " S=60", FourBags, new WaterProfileBuilder().AddMg(25).Build()).Recipes[0];

        recipe.Mix.Single(salt => salt.Sulfur.Value > 0).Weight.Value.Should().BeApproximately(25.355, 0.005);
        Deviation(recipe, "N").Should().BeApproximately(0.0876, 0.0001);
        Deviation(recipe, "Mg").Should().BeApproximately(0, 1e-4);
        Deviation(recipe, "S").Should().BeApproximately(-0.4502, 0.0002);
    }

    [Theory]
    [InlineData(AcidKind.Sulfuric)]
    [InlineData(AcidKind.Phosphoric)]
    [Trait("Category", "Unit")]
    public void Find_WhatTheAcidCarries_IsNotWeighedOutAgain(AcidKind kind)
    {
        // 1 meq/L: 16 ppm of sulfur, or 31 of phosphorus.
        AcidPlan acid = AcidDose.Calculate(1.2, 7.6, 5.8, kind == AcidKind.Sulfuric ? Acid.Sulfuric98 : Acid.Phosphoric85, 100);
        Fertilizer[] shelf =
        [
            new FertilizerBuilder().AddName("P").AddP(20).Build(),
            new FertilizerBuilder().AddName("S").AddS(20).Build(),
        ];

        Recipe recipe = RecipeFinder.Find(new RecipeRequest
        {
            Target = new PpmTargetParser().Parse("P=60 S=60 L=100"),
            Fertilizers = shelf,
            Acid = acid,
        }).Recipes[0];

        acid.NutrientPpm.Should().BeGreaterThan(10);
        string carried = kind == AcidKind.Sulfuric ? "S" : "P";
        foreach (Fertilizer salt in recipe.Mix)
        {
            double fromAcid = salt.Name.Value == carried ? acid.NutrientPpm : 0;
            salt.Weight.Value.Should().BeApproximately((60 - fromAcid) / 2, 0.001, because: salt.Name.Value);
        }

        recipe.Mix.Should().HaveCount(2);
        Actual(recipe, "P").Should().BeApproximately(60, 0.001);
        Actual(recipe, "S").Should().BeApproximately(60, 0.001);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WhenExact_ListsOtherExactRecipesLightestFirst()
    {
        IReadOnlyList<Recipe> recipes = Find(Start,
            [.. SixSalts, .. new FertilizerCollectionBuilder().Dkp().CalciumNitrateTetrahydrate().CalciumMonobasicPhosphate().Build()]).Recipes;

        recipes.Should().HaveCountGreaterThan(1);
        recipes.Should().OnlyContain(recipe => recipe.Status == RecipeStatus.Exact);
        recipes.Select(recipe => recipe.Mix.Sum(salt => salt.Weight.Value)).Should().BeInAscendingOrder();
        recipes.Select(recipe => string.Join('+', recipe.Mix.Select(salt => salt.Name.Value).Order()))
            .Should().OnlyHaveUniqueItems();
    }

    /// <summary>
    /// Topping up one element, or the last one the water leaves short: a single salt does it and the rest of the
    /// shelf is of no use without it. That leaves no other recipe to offer. It used to throw and lose the one found.
    /// </summary>
    [Theory]
    [InlineData("Fe=2 L=100", 0, false)]
    [InlineData("Fe=2 L=100", 0, true)]
    [InlineData("N=0 Fe=2 L=100", 0, true)]
    [InlineData("Mg=50 L=100", 0, true)]
    [InlineData("N=150 Mg=50 L=100", 150, true)]
    [Trait("Category", "Unit")]
    public void Find_WhenOnlyOneSaltIsOfAnyUse_ReturnsItAlone(string target, double nitrateInWater, bool wholeShelf)
    {
        Fertilizer iron = new FertilizerCollectionBuilder().IronEdta().Build().Single();
        IReadOnlyList<Fertilizer> shelf = wholeShelf ? [.. FourBags, iron] : [iron];

        RecipeResult result = Find(target, shelf, new WaterProfileBuilder().AddNitrate(nitrateInWater).Build());

        Recipe recipe = result.Recipes.Should().ContainSingle().Subject;
        recipe.Status.Should().Be(RecipeStatus.Exact);
        Fertilizer salt = recipe.Mix.Should().ContainSingle().Subject;

        // 2 ppm of iron or 50 of magnesium in 100 L is 0.2 g or 5 g of the element.
        double grams = target.Contains("Fe") ? 0.2 / (iron.Iron.Value / 100) : 5 / (salt.Magnesium.Value / 100);
        salt.Weight.Value.Should().BeApproximately(grams, grams * Recipe.ExactTolerance);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Find_TwoBagsOfOneSalt_UsesOneAndNamesTheOther()
    {
        Fertilizer twin = new FertilizerBuilder().AddName("Another brand").AddType(ConcentrateType.A)
            .AddNo3(14.4).AddNh4(1.1).AddCaNonChelated(19).Build();

        // Six salts, because only an exact recipe has alternatives, and one made from the twin is not another recipe.
        IReadOnlyList<Recipe> recipes = Find(Start, [.. SixSalts, twin]).Recipes;

        recipes[0].Status.Should().Be(RecipeStatus.Exact);
        recipes[0].Mix.Should().Contain(salt => salt.Name.Value == CalciumNitrateBag.Name.Value);
        recipes[0].Mix.Substitutes.Should().ContainSingle().Which.Name.Value.Should().Be("Another brand");
        recipes.Should().OnlyContain(recipe => recipe.Mix.All(salt => salt.Name.Value != "Another brand"));
    }

    /// <summary>
    /// A solver that gives up on the weight has already settled the misses, so the recipe stands. One that gives up
    /// at the first step has settled nothing.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WhenTheSolverFailsALaterStep_KeepsWhatTheEarlierOnesAchieved()
    {
        RecipeRequest request = new() { Target = new PpmTargetParser().Parse(Start), Fertilizers = FourBags };

        RecipeFinder.Find(request, new FailingSolver(IsAboutWeight)).Recipes[0]
            .WorstDeviation.Should().BeApproximately(0.088, 0.0005);
        Assert.Throws<InvalidOperationException>(() => RecipeFinder.Find(request, new FailingSolver(problem => !IsAboutWeight(problem))));
    }

    /// <summary>
    /// The recipe is already found and exact when its alternatives are looked for. One that cannot be solved is one
    /// alternative fewer, not the loss of the recipe.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WhenTheSolverFailsAnAlternative_KeepsTheRecipe()
    {
        RecipeRequest request = new() { Target = new PpmTargetParser().Parse(Start), Fertilizers = SixSalts };

        RecipeFinder.Find(request, new FailingSolver(problem => problem.Variables.Keys.Count(IsSalt) < SixSalts.Count))
            .Recipes.Should().ContainSingle().Which.Status.Should().Be(RecipeStatus.Exact);
    }

    private static bool IsSalt(string variable) => Guid.TryParse(variable, out _);

    private static bool IsAboutWeight(OptimizationProblem problem) => problem.Objective.Coefficients.Keys.All(IsSalt);

    private sealed class FailingSolver(Func<OptimizationProblem, bool> failsOn) : IOptimizationProblemSolver
    {
        public Dictionary<string, double>? Solve(OptimizationProblem problem) =>
            failsOn(problem) ? null : new SimplexOptimizationSolver().Solve(problem);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Find_InvalidInput_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => RecipeFinder.Find(null!));
        Assert.Throws<InvalidOperationException>(() => Find(Start, [.. FourBags, CalciumNitrateBag]));
        Assert.Throws<ArgumentException>(() => Find("N=Infinity P=10", FourBags));
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Find_Cancelled_Throws()
    {
        RecipeRequest request = new() { Target = new PpmTargetParser().Parse(Start), Fertilizers = SixSalts };

        Assert.Throws<OperationCanceledException>(
            () => RecipeFinder.Find(request, cancellationToken: new CancellationToken(canceled: true)));
    }
}
