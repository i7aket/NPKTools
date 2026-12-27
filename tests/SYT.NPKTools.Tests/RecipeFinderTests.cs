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
        [CalciumNitrateBag, .. new FertilizerCollectionBuilder().K().Mkp().Mgs().Build()];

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
        Fertilizer[] shelf = [CompleteFeed, CalciumNitrateBag, .. new FertilizerCollectionBuilder().Mgs().Build()];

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
        WaterProfile water = new WaterProfileBuilder().AddCa(100).AddMg(30).Build();

        RecipeResult result = Find("Ca=80 Mg=30", SixSalts, water);

        result.Outcome.Should().Be(RecipeOutcome.NothingToAdd);
        result.Recipes.Should().BeEmpty();
        result.Unsupplied.Should().BeEmpty();
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WhenNothingOnTheShelfHelps_IsImpossibleAndSaysWhatIsMissing()
    {
        RecipeResult result = Find("Ca=80 Mg=30", new FertilizerCollectionBuilder().K().Mkp().Build());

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

        RecipeResult result = Find("N=10 K=200", new FertilizerCollectionBuilder().K().Build(), water);

        result.Outcome.Should().Be(RecipeOutcome.Impossible);
        result.Unsupplied.Should().BeEmpty();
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

    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WhenExact_ListsOtherExactRecipesLightestFirst()
    {
        IReadOnlyList<Recipe> recipes = Find(Start,
            [.. SixSalts, .. new FertilizerCollectionBuilder().Dkp().CalciumNitrate().CalciumMonobasicPhosphate().Build()]).Recipes;

        recipes.Should().HaveCountGreaterThan(1);
        recipes.Should().OnlyContain(recipe => recipe.Status == RecipeStatus.Exact);
        recipes.Select(recipe => recipe.Mix.Sum(salt => salt.Weight.Value)).Should().BeInAscendingOrder();
        recipes.Select(recipe => string.Join('+', recipe.Mix.Select(salt => salt.Name.Value).Order()))
            .Should().OnlyHaveUniqueItems();
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Find_TwoBagsOfOneSalt_UsesOneAndNamesTheOther()
    {
        Fertilizer twin = new FertilizerBuilder().AddName("Another brand").AddType(ConcentrateType.A)
            .AddNo3(14.4).AddNh4(1.1).AddCaNonChelated(19).Build();

        Recipe recipe = Find(Start, [.. FourBags, twin]).Recipes[0];

        recipe.Mix.Should().Contain(salt => salt.Name.Value == CalciumNitrateBag.Name.Value);
        recipe.Mix.Should().NotContain(salt => salt.Name.Value == "Another brand");
        recipe.Mix.Substitutes.Should().ContainSingle().Which.Name.Value.Should().Be("Another brand");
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

        RecipeFinder.Find(request, new FailingSolver(failOnCall: 3)).Recipes[0]
            .WorstDeviation.Should().BeApproximately(0.088, 0.0005);
        Assert.Throws<InvalidOperationException>(() => RecipeFinder.Find(request, new FailingSolver(failOnCall: 1)));
    }

    private sealed class FailingSolver(int failOnCall) : IOptimizationProblemSolver
    {
        private int _calls;

        public Dictionary<string, double>? Solve(OptimizationProblem problem) =>
            ++_calls == failOnCall ? null : new SimplexOptimizationSolver().Solve(problem);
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
