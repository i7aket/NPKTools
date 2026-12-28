using AwesomeAssertions;
using SYT.NPKTools.Fertilizers;
using SYT.NPKTools.Nutrients;
using SYT.NPKTools.Recipes;
using Xunit;

namespace SYT.NPKTools.Tests;

/// <summary>
/// What <see cref="RecipeFinder"/> refuses to do for the sake of a closer recipe: feed ammonium or urea, load chloride,
/// or use the salt of a micronutrient as a source of sulfur or nitrogen.
/// </summary>
public class RecipeLimitsTests
{
    // YaraLiva Calcinit: 14.4 % nitrate N, 1.1 % ammonium N, 19 % Ca.
    private static readonly Fertilizer CalciumNitrateBag = new FertilizerBuilder()
        .AddName("Calcium nitrate, greenhouse grade").AddNo3(14.4).AddNh4(1.1).AddCaNonChelated(19).Build();

    private static readonly IReadOnlyList<Fertilizer> FourBags =
        [CalciumNitrateBag, .. new FertilizerCollectionBuilder().PotassiumNitrate().Mkp().MagnesiumSulfate().Build()];

    private static readonly Fertilizer CompleteFeed = new FertilizerBuilder().AddName("4-18-38")
        .AddNo3(4).AddP(18 * 0.43642).AddK(38 * 0.83013).AddMgNonChelated(0.3)
        .AddFeDtpa(0.4).AddMnEdta(0.2).AddZnEdta(0.05).AddCuEdta(0.05).AddB(0.2).AddMo(0.01).Build();

    private const string Start = "N=150 P=50 K=210 Ca=160 Mg=50 L=100";
    private const string Readme = "N=150 P=50 K=200 Ca=100 Mg=50 L=100";

    private static RecipeResult Find(string target, IReadOnlyList<Fertilizer> shelf, WaterProfile? water = null, AcidPlan? acid = null) =>
        RecipeFinder.Find(new RecipeRequest
        {
            Target = new PpmTargetParser().Parse(target),
            Fertilizers = shelf,
            Water = water ?? WaterProfile.Pure,
            Acid = acid,
        });

    private static double Actual(Recipe recipe, string element) =>
        recipe.Elements.SingleOrDefault(e => e.Element == element)?.Actual ?? 0;

    private static double AmmoniumShare(Recipe recipe) =>
        (recipe.InTank.Nitrogen.Ammonium + recipe.InTank.Nitrogen.Amine) / recipe.InTank.Nitrogen.Value;

    /// <summary>
    /// Sulfur is asked for, iron is not, and iron sulfate is the only salt with sulfur. It used to be poured in for
    /// the sulfur: 113 ppm of iron.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_SulfurFromIronSulfateAlone_LeavesTheIronOut()
    {
        Fertilizer[] shelf = [CalciumNitrateBag, .. new FertilizerCollectionBuilder().PotassiumNitrate().Mkp().Mag().IronSulfate().Build()];

        RecipeResult result = Find(Start + " S=65", shelf);

        result.Recipes[0].InTank.Iron.Value.Should().Be(0);
        result.Unsupplied.Should().Equal("S");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(20)]    // what the water holds counts towards the ceiling
    [InlineData(60)]    // and when it is over already, no salt adds to it
    [Trait("Category", "Unit")]
    public void Find_WithPotassiumChlorideOnTheShelf_KeepsChlorideUnderTheCeiling(double inWater)
    {
        IReadOnlyList<Fertilizer> shelf = [.. FourBags, .. new FertilizerCollectionBuilder().Mop().Build()];

        Recipe recipe = Find(Start, shelf, new WaterProfileBuilder().AddCl(inWater).Build()).Recipes[0];

        recipe.InTank.Chlorine.Value.Should().BeLessThanOrEqualTo(Math.Max(35, inWater) * 1.0001);
    }

    /// <summary>
    /// Without potassium nitrate the nitrogen has to come from somewhere, and urea is the lightest source there is.
    /// </summary>
    [Theory]
    [InlineData(Start, 0, false)]
    [InlineData(Readme, 0, false)]
    [InlineData(Readme, 2, false)]    // ammonium in the water takes up part of the room
    [InlineData(Readme, 0, true)]     // nitric acid makes more of it
    [Trait("Category", "Unit")]
    public void Find_WithAmmoniumAndUreaOnTheShelf_KeepsThemToATenthOfTheNitrogen(string target, double inWater, bool acidified)
    {
        AcidPlan? acid = acidified ? AcidDose.Calculate(2, 7.6, 5.8, Acid.Nitric60, 100) : null;

        Recipe recipe = Find(target, ReducedNitrogen, new WaterProfileBuilder().AddAmmonium(inWater).Build(), acid).Recipes[0];

        AmmoniumShare(recipe).Should().BeApproximately(0.10, 0.0001, because: "here every bit of the room is of use");
    }

    /// <summary>
    /// More ammonium in the water than the whole recipe may hold. The salts keep to a tenth of what they bring, but do
    /// not make up for the rest with nitrate: that would take 400 ppm of nitrogen for 150.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WithTooMuchAmmoniumInTheWater_DoesNotMakeItWorse()
    {
        Recipe recipe = Find(Start, ReducedNitrogen, new WaterProfileBuilder().AddAmmonium(40).Build()).Recipes[0];

        double reduced = recipe.InTank.Nitrogen.Ammonium + recipe.InTank.Nitrogen.Amine - 40;
        reduced.Should().BeLessThanOrEqualTo(0.1001 * (recipe.InTank.Nitrogen.Value - 40));
        recipe.InTank.Nitrogen.Value.Should().BeLessThan(200);
        recipe.Warnings.Should().ContainSingle().Which.Element.Should().Be("N");
    }

    /// <summary>
    /// No nitrogen in the target, and calcium nitrate on the shelf, which holds nothing that was asked for. It must not
    /// be counted on to dilute the ammonium of a phosphate, since it will not be in the recipe.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WithoutNitrogenInTheTarget_StillKeepsAmmoniumToATenth()
    {
        IReadOnlyList<Fertilizer> shelf = [CalciumNitrateBag, .. new FertilizerCollectionBuilder().Dkp().Map().Build()];

        Recipe recipe = Find("P=50 K=100 L=100", shelf, new WaterProfileBuilder().AddNitrate(4).Build()).Recipes[0];

        recipe.InTank.Nitrogen.Ammonium.Should().BeGreaterThan(0);
        AmmoniumShare(recipe).Should().BeLessThanOrEqualTo(0.1001);
    }

    private static readonly IReadOnlyList<Fertilizer> ReducedNitrogen =
    [
        CalciumNitrateBag,
        .. new FertilizerCollectionBuilder().Sop().Mkp().MagnesiumSulfate().Urea().Map().AmmoniumSulfate().AmmoniumNitrate().Build(),
    ];

    /// <summary>
    /// The nitrates of four metals, whose nitrogen the recipe can use. On the README target there is a little too
    /// little of it, and the salt was poured in: 44 ppm of copper for 0.05. On the starting target there is too much,
    /// and the salt was left out: no copper at all. What was asked for is what goes in.
    /// </summary>
    [Theory]
    [InlineData(Readme, "Cu", 0.05)]
    [InlineData(Readme, "Zn", 0.3)]
    [InlineData(Readme, "Mn", 0.5)]
    [InlineData(Readme, "Fe", 2)]
    [InlineData(Start, "Cu", 0.05)]
    [InlineData(Start, "Zn", 0.3)]
    [InlineData(Start, "Mn", 0.5)]
    [InlineData(Start, "Fe", 2)]
    [Trait("Category", "Unit")]
    public void Find_AMicronutrientFromItsNitrate_IsDosedForItselfAndNotForTheNitrogen(string target, string element, double wanted)
    {
        FertilizerCollectionBuilder nitrate = new();
        Fertilizer[] shelf =
        [
            .. FourBags,
            .. (element switch
            {
                "Cu" => nitrate.CopperNitrate(),
                "Zn" => nitrate.ZincNitrate(),
                "Mn" => nitrate.ManganeseNitrate(),
                _ => nitrate.IronNitrate(),
            }).Build(),
        ];

        Recipe recipe = Find(FormattableString.Invariant($"{target} {element}={wanted}"), shelf).Recipes[0];

        Actual(recipe, element).Should().BeApproximately(wanted, wanted * Recipe.ExactTolerance);
    }

    /// <summary>
    /// The feed brings part of the iron or all of it. The nitrate makes up what is missing, rather than the whole
    /// target once more on top: 4 ppm for 2.
    /// </summary>
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [Trait("Category", "Unit")]
    public void Find_AMicronutrientTheFeedBringsToo_IsNotDosedTwice(double iron)
    {
        IReadOnlyList<Fertilizer> shelf =
        [
            CalciumNitrateBag, CompleteFeed,
            .. new FertilizerCollectionBuilder().PotassiumNitrate().MagnesiumSulfate().AmmoniumNitrate().IronNitrate().Build(),
        ];

        Recipe recipe = Find(FormattableString.Invariant($"{Readme} Fe={iron}"), shelf).Recipes[0];

        double fromFeed = recipe.Mix.Single(salt => salt.Name.Value == "4-18-38").Weight.Value * 0.4 / 10;
        fromFeed.Should().BeGreaterThan(1.5);
        Actual(recipe, "Fe").Should().BeApproximately(Math.Max(iron, fromFeed), 0.01);
    }

    /// <summary>
    /// Magnesium sulfate with 4 % of manganese and 1 % of zinc, sold for foliar sprays. As the only magnesium on the
    /// shelf it would bring 25 ppm of manganese.
    /// </summary>
    [Theory]
    [InlineData("", 0)]
    [InlineData(" Mn=0.5", 0.5)]
    [InlineData(" Mn=0.5 Zn=0.1", 0.5)]
    [Trait("Category", "Unit")]
    public void Find_MagnesiumFromAMicronutrientMix_StopsAtTheMicronutrient(string micro, double manganese)
    {
        Fertilizer spray = new FertilizerBuilder().AddName("Epsom salt with Mn and Zn")
            .AddMgNonChelated(7.8).AddS(13.6).AddMnNonChelated(4).AddZnNonChelated(1).Build();

        Recipe recipe = Find(Start + micro, [CalciumNitrateBag, .. new FertilizerCollectionBuilder().PotassiumNitrate().Mkp().Build(), spray]).Recipes[0];

        recipe.InTank.Manganese.Value.Should().BeLessThanOrEqualTo(manganese * 1.001);
    }

    /// <summary>
    /// Greenhouse calcium nitrate with 0.3 % of boron holds one micronutrient too, but it is a bag of calcium. It
    /// takes part whole, with the boron asked for or not.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData(" B=0.3")]
    [Trait("Category", "Unit")]
    public void Find_CalciumNitrateWithBoron_IsStillASourceOfCalcium(string boron)
    {
        Recipe recipe = Find(Start + boron, [WithBoron, .. FourBags.Skip(1)]).Recipes[0];

        recipe.InTank.Calcium.Value.Should().BeGreaterThan(140);
        recipe.InTank.Boron.Value.Should().BeApproximately(recipe.InTank.Calcium.Value * 0.3 / 19, 1e-6);
    }

    /// <summary>
    /// With the same bag without boron next to it, both make an exact recipe, and there is no reason to go over the
    /// limit for the one that is a gram lighter.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_BetweenTwoBags_TakesNoMoreOfTheUnaskedMicronutrientThanTheLimit()
    {
        Fertilizer lighter = new FertilizerBuilder().AddName("Calcium nitrate with boron, slightly richer")
            .AddNo3(14.544).AddNh4(1.111).AddCaNonChelated(19.19).AddB(0.3).Build();

        Recipe recipe = Find(Start, [lighter, .. FourBags, .. new FertilizerCollectionBuilder().Sop().Mag().Build()]).Recipes[0];

        recipe.Status.Should().Be(RecipeStatus.Exact);
        recipe.InTank.Boron.Value.Should().BeLessThanOrEqualTo(1.001);
    }

    private static readonly Fertilizer WithBoron = new FertilizerBuilder()
        .AddName("Calcium nitrate with boron").AddNo3(14.4).AddNh4(1.1).AddCaNonChelated(19).AddB(0.3).Build();

    /// <summary>
    /// A salt that holds a trace of what is asked for, next to a micronutrient nobody asked for.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_IronFromATraceInZincSulfate_IsNotASource()
    {
        Fertilizer zinc = new FertilizerBuilder().AddName("Zinc sulfate").AddZnNonChelated(36).AddFeNonChelated(0.1).AddS(17).Build();

        RecipeResult result = Find("Fe=2 L=100", [zinc]);

        result.Outcome.Should().Be(RecipeOutcome.Impossible);
        result.Unsupplied.Should().Equal("Fe");
    }

    /// <summary>
    /// The usual source of molybdenum is an ammonium salt. Mixing micronutrients on their own, its nitrogen is all
    /// ammonium, and there is so little of it that the limit is not about it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_MolybdenumAloneFromAnAmmoniumSalt_IsStillDosed()
    {
        Fertilizer molybdate = new FertilizerBuilder().AddName("Ammonium molybdate").AddMo(54.3).AddNh4(6.8).Build();

        RecipeResult result = Find("Mo=0.05 L=100", [molybdate]);

        result.Outcome.Should().Be(RecipeOutcome.Found);
        result.Recipes[0].InTank.Molybdenum.Value.Should().BeApproximately(0.05, 0.0001);
    }

    /// <summary>
    /// 4-18-38 for tomatoes: 1.3 ppm of boron and 0.33 of copper come with the phosphorus. The recipe stands, and says so,
    /// whether those were asked for or not.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData(" B=0.3 Cu=0.05")]
    [Trait("Category", "Unit")]
    public void Find_ACompleteFeedOverALimit_IsUsedAndWarnedAbout(string micro)
    {
        Recipe recipe = Find(Start + micro, [CompleteFeed, CalciumNitrateBag, .. new FertilizerCollectionBuilder().MagnesiumSulfate().Build()]).Recipes[0];

        double grams = recipe.Mix.Single(salt => salt.Name.Value == "4-18-38").Weight.Value;
        recipe.Warnings.Select(warning => (warning.Element, warning.Limit)).Should().Equal(("Cu", 0.2), ("B", 1));
        recipe.Warnings[0].Actual.Should().BeApproximately(grams * 0.05 / 10, 1e-9);
        recipe.Warnings[1].Actual.Should().BeApproximately(grams * 0.2 / 10, 1e-9);
    }

    /// <summary>
    /// A slip of the decimal point: 5 ppm of boron is what was asked for and what goes in, and it is still too much.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_TooMuchBoronInTheTarget_IsExactAndWarnedAbout()
    {
        Recipe recipe = Find("B=5 L=100", new FertilizerCollectionBuilder().BoricAcid().Build()).Recipes[0];

        recipe.Status.Should().Be(RecipeStatus.Exact);
        LimitWarning warning = recipe.Warnings.Should().ContainSingle().Subject;
        (warning.Element, warning.Limit).Should().Be(("B", 1));
        warning.Actual.Should().BeApproximately(5, 0.001);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Find_AnOrdinaryRecipe_HasNoWarnings()
    {
        IReadOnlyList<Fertilizer> shelf =
        [
            .. FourBags,
            .. new FertilizerCollectionBuilder().Sop().Mag().IronEdta().ManganeseSulfate().ZincSulfate().CopperSulfate()
                .BoricAcid().SodiumMolybdate().Build(),
        ];

        Recipe recipe = Find(Start + " Fe=2 Mn=0.5 Zn=0.3 B=0.3 Cu=0.05 Mo=0.05", shelf).Recipes[0];

        recipe.Status.Should().Be(RecipeStatus.Exact);
        recipe.Warnings.Should().BeEmpty();
    }

    /// <summary>
    /// When the water covers the target there is no recipe to carry a warning, and the copper is there all the same.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WaterOverALimit_IsWarnedAboutWithoutARecipe()
    {
        RecipeResult result = Find("Ca=80", FourBags, new WaterProfileBuilder().AddCa(100).AddCu(0.5).AddAmmonium(3).AddNitrate(3).Build());

        result.Outcome.Should().Be(RecipeOutcome.NothingToAdd);
        result.WaterWarnings.Select(warning => warning.Element).Should().Equal("N", "Cu");
        result.WaterWarnings[0].Actual.Should().Be(3);
        result.WaterWarnings[0].Limit.Should().BeApproximately(0.6, 1e-9);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Check_Urea_CountsAsAmmonium()
    {
        IReadOnlyList<Fertilizer> urea =
            [new FertilizerBuilder().AddName("Half urea").AddNo3(10).AddNh2(10).Build().With(new FertilizerWeight(1))];

        LimitWarning warning = RecipeLimits.Default.Check(new PpmCalculationService().CalculatePpm(urea)).Should().ContainSingle().Subject;

        (warning.Element, warning.Actual, warning.Limit).Should().Be(("N", 100, 20));
    }

    [Theory]
    [InlineData(" Cl=60", 60)]    // asked for
    [InlineData(" Cl=10", 10)]    // and asked for less
    [Trait("Category", "Unit")]
    public void Find_ChlorideInTheTarget_ReplacesTheCeiling(string chloride, double expected)
    {
        Recipe recipe = Find(Start + chloride, [.. FourBags, .. new FertilizerCollectionBuilder().Mop().Build()]).Recipes[0];

        recipe.InTank.Chlorine.Value.Should().BeApproximately(expected, 0.01);
        recipe.Warnings.Should().HaveCount(expected > 35 ? 1 : 0);
    }

    /// <summary>
    /// The grower's own limits are the ones that count, and infinity is none: the recipe is then the one from before there
    /// were any.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WithLimitsOfYourOwn_UsesThem()
    {
        RecipeRequest request = new()
        {
            Target = new PpmTargetParser().Parse(Start),
            Fertilizers = [.. FourBags, .. new FertilizerCollectionBuilder().Mop().Build()],
        };
        Recipe With(RecipeLimits limits) => RecipeFinder.Find(request with { Limits = limits }).Recipes[0];

        With(new() { Chloride = 50 }).InTank.Chlorine.Value.Should().BeApproximately(50, 0.01);
        With(new() { Chloride = 0 }).InTank.Chlorine.Value.Should().BeApproximately(0, 1e-6);
        With(new() { Chloride = double.PositiveInfinity, AmmoniumShare = double.PositiveInfinity })
            .InTank.Chlorine.Value.Should().BeApproximately(83.892, 0.01);
        AmmoniumShare(With(new() { AmmoniumShare = 0.02 })).Should().BeLessThanOrEqualTo(0.02001);
        Assert.Throws<ArgumentException>(() => With(new() { Chloride = -1 }));
        Assert.Throws<ArgumentException>(() => With(new() { Boron = double.NaN }));
        Assert.Throws<ArgumentNullException>(() => With(null!));
    }

    /// <summary>
    /// The figures the documentation gives a source for. Changing one means changing what is said about it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Default_IsWhatTheDocumentationSays()
    {
        RecipeLimits.Default.Should().Be(new RecipeLimits
        {
            AmmoniumShare = 0.10,
            Chloride = 35,
            Iron = 5,
            Manganese = 2,
            Zinc = 2,
            Copper = 0.2,
            Boron = 1,
            Molybdenum = 0.15,
        });
    }

    /// <summary>
    /// Each limit is compared with its own element: every one of them is over in turn, and only that one is reported.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Check_EachMicronutrient_AgainstItsOwnLimit()
    {
        (string Element, Func<WaterProfileBuilder, WaterProfileBuilder> Over, Func<WaterProfileBuilder, WaterProfileBuilder> Under)[] all =
        [
            ("Fe", water => water.AddFe(5.1), water => water.AddFe(4.9)),
            ("Cu", water => water.AddCu(0.21), water => water.AddCu(0.19)),
            ("Mn", water => water.AddMn(2.1), water => water.AddMn(1.9)),
            ("Zn", water => water.AddZn(2.1), water => water.AddZn(1.9)),
            ("B", water => water.AddB(1.1), water => water.AddB(0.9)),
            ("Mo", water => water.AddMo(0.16), water => water.AddMo(0.14)),
            ("Cl", water => water.AddCl(36), water => water.AddCl(34)),
        ];

        foreach (var (element, over, under) in all)
        {
            RecipeLimits.Default.Check(over(new WaterProfileBuilder()).Build().AsPpm())
                .Should().ContainSingle().Which.Element.Should().Be(element);
            RecipeLimits.Default.Check(under(new WaterProfileBuilder()).Build().AsPpm()).Should().BeEmpty(because: element);
        }

        Assert.Throws<ArgumentNullException>(() => RecipeLimits.Default.Check(null!));
    }

    /// <summary>
    /// A mix of trace elements is dosed to come closest to all of them, not until the last one is met.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_AMixOfTraceElements_IsNotPouredInForTheScarcestOne()
    {
        Fertilizer mix = new FertilizerBuilder().AddName("Trace mix").AddFeEdta(7).AddCuEdta(0.5).Build();

        Recipe recipe = Find("Fe=2 Cu=0.05 L=100", [mix]).Recipes[0];

        recipe.InTank.Copper.Value.Should().BeApproximately(0.05, 0.0001);
        recipe.InTank.Iron.Value.Should().BeApproximately(0.7, 0.001);
    }

    // A chelated mix of trace elements. Made up, in the proportions such mixes have; the calcium comes with the chelates.
    private static FertilizerBuilder TraceMix(string name) => new FertilizerBuilder().AddName(name)
        .AddFeEdta(3.84).AddMnEdta(2.57).AddZnEdta(0.53).AddCuEdta(0.53).AddB(0.52).AddMo(0.13);

    private const string Traces = " Fe=2 Mn=0.5 Zn=0.3 B=0.3 Cu=0.05 Mo=0.05";

    /// <summary>
    /// The calcium or potassium in the mix must not decide its dose. Where the bags left a little of it missing, the mix
    /// went in until the iron was met, with 0.28 ppm of copper for 0.05; where they did not, it was left out.
    /// </summary>
    [Theory]
    [InlineData(Start, "Ca")]
    [InlineData(Readme, "Ca")]
    [InlineData("N=168 P=31 K=273 Ca=180 Mg=48 L=100", "Ca")]    // Steiner
    [InlineData("N=210 P=31 K=234 Ca=200 Mg=48 L=100", "Ca")]    // Hoagland
    [InlineData("N=190 P=45 K=310 Ca=150 Mg=45 L=100", "Ca")]    // tomato
    [InlineData(Start, "K")]
    [InlineData(Readme, "K")]
    [InlineData(Start, "Mg")]
    [InlineData(Readme, "Mg")]
    [Trait("Category", "Unit")]
    public void Find_AMixOfTraceElements_IsDosedForThemAndNotForItsMacronutrient(string target, string macro)
    {
        FertilizerBuilder builder = TraceMix("Trace mix");
        Fertilizer mix = (macro switch
        {
            "Ca" => builder.AddCaNonChelated(2.57),
            "K" => builder.AddK(8),
            _ => builder.AddMgNonChelated(2),
        }).Build();

        Recipe recipe = Find(target + Traces, [.. FourBags, mix]).Recipes[0];

        // The dose with the smallest sum of relative misses: the manganese is met, the copper twice over.
        Actual(recipe, "Mn").Should().BeApproximately(0.5, 0.001);
        Actual(recipe, "Cu").Should().BeApproximately(0.5 * 0.53 / 2.57, 0.001);
        Actual(recipe, "Fe").Should().BeApproximately(0.5 * 3.84 / 2.57, 0.001);
        recipe.Warnings.Should().BeEmpty();
    }

    /// <summary>
    /// What the mix leaves short comes from the salt of that element, and only that much of it.
    /// </summary>
    [Theory]
    [InlineData(Start)]
    [InlineData(Readme)]
    [Trait("Category", "Unit")]
    public void Find_AMixOfTraceElementsAndASaltOfOne_AddUpToTheTarget(string target)
    {
        Fertilizer mix = TraceMix("Trace mix").AddCaNonChelated(2.57).Build();

        Recipe recipe = Find(target + Traces, [.. FourBags, mix, .. new FertilizerCollectionBuilder().IronNitrate().Build()]).Recipes[0];

        recipe.Mix.Should().Contain(salt => salt.Name.Value == "Trace mix");
        Actual(recipe, "Fe").Should().BeApproximately(2, 0.002);
        Actual(recipe, "Mn").Should().BeApproximately(0.5, 0.001);
        recipe.Warnings.Should().BeEmpty();
    }

    /// <summary>
    /// A feed that covers the manganese and copper leaves nothing for the mix to do about them.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_AMixOfTraceElementsNextToAFeed_CountsWhatTheFeedBrings()
    {
        Fertilizer mix = TraceMix("Trace mix").AddCaNonChelated(2.57).Build();
        IReadOnlyList<Fertilizer> bags = [CompleteFeed, CalciumNitrateBag, .. new FertilizerCollectionBuilder().MagnesiumSulfate().Build()];

        Recipe without = Find(Start + Traces, bags).Recipes[0];
        Recipe with = Find(Start + Traces, [.. bags, mix]).Recipes[0];

        Actual(without, "Mn").Should().BeGreaterThan(0.5);
        Actual(with, "Mn").Should().BeApproximately(Actual(without, "Mn"), 0.01);
        Actual(with, "Cu").Should().BeApproximately(Actual(without, "Cu"), 0.01);
    }

    /// <summary>
    /// The mix leaves iron short, and the feed holds some. That is no reason to pour in the feed before N, P, K, Ca and Mg.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_IronTheMixLeavesShort_IsNotChasedWithAFeed()
    {
        static double WorstMacro(Recipe recipe) => recipe.Elements
            .Where(element => element.Element is "N" or "P" or "K" or "Ca" or "Mg").Max(element => Math.Abs(element.Deviation!.Value));
        Fertilizer mix = TraceMix("Trace mix").AddCaNonChelated(2.57).Build();

        Recipe without = Find(Start + Traces, [.. FourBags, CompleteFeed]).Recipes[0];
        Recipe with = Find(Start + Traces, [.. FourBags, CompleteFeed, mix]).Recipes[0];

        WorstMacro(with).Should().BeLessThanOrEqualTo(WorstMacro(without) + 0.005);
    }

    /// <summary>
    /// Copper is not asked for, and the only iron brings two parts of it to seven. The mix stops at the limit for copper.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_AMixWithAMicronutrientNobodyAskedFor_StopsAtItsLimit()
    {
        Fertilizer mix = new FertilizerBuilder().AddName("Iron and copper").AddFeEdta(7).AddCuEdta(2).Build();

        Recipe recipe = Find("Fe=2 L=100", [mix]).Recipes[0];

        recipe.InTank.Copper.Value.Should().BeApproximately(0.2, 0.0001);
        recipe.Warnings.Should().BeEmpty();
    }

    /// <summary>
    /// Where there is nitrate to dilute it with, the ammonium of an iron salt takes up part of the room like any other.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_AmmoniumInAnIronSalt_CountsTowardsTheTenth()
    {
        Fertilizer iron = new FertilizerBuilder().AddName("Ammonium iron salt").AddFeNonChelated(18).AddNh4(7).Build();

        Recipe recipe = Find(Readme + " Fe=4", [.. ReducedNitrogen, iron]).Recipes[0];

        Actual(recipe, "Fe").Should().BeApproximately(4, 0.004);
        AmmoniumShare(recipe).Should().BeApproximately(0.10, 0.0001);
    }

    /// <summary>
    /// With less iron and zinc to come from the salts there is more of the feed in the second recipe, and so more zinc,
    /// which had been met by its nitrate: 0.455 ppm for 0.249.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Find_WhenTheSecondRecipeTakesMoreOfTheFeed_TheDosesFollow()
    {
        IReadOnlyList<Fertilizer> shelf =
            [CompleteFeed, .. new FertilizerCollectionBuilder().IronNitrate().Map().ZincNitrate().Build()];

        Recipe recipe = Find("N=186 P=37 K=130 Ca=63 Mg=25 S=70 Fe=3.633 Mn=0.431 Zn=0.249 Mo=0.074 L=100", shelf).Recipes[0];

        Actual(recipe, "Zn").Should().BeApproximately(0.249, 0.001);
        Actual(recipe, "Fe").Should().BeApproximately(3.633, 0.004);
    }

    private static readonly Fertilizer Molybdate =
        new FertilizerBuilder().AddName("Ammonium molybdate").AddMo(54.3).AddNh4(6.8).Build();

    /// <summary>
    /// Nitrogen is asked for and nothing on the shelf has nitrate to dilute the 0.006 ppm of ammonium with. That is no
    /// reason to leave the molybdenum out, nor to warn.
    /// </summary>
    [Theory]
    [InlineData("P=50 K=200 Mo=0.05 L=100")]
    [InlineData("N=150 P=50 K=200 Mo=0.05 L=100")]
    [Trait("Category", "Unit")]
    public void Find_MolybdenumFromAnAmmoniumSaltWithoutNitrate_IsStillDosed(string target)
    {
        Recipe recipe = Find(target, [Molybdate, .. new FertilizerCollectionBuilder().Mkp().Sop().Build()]).Recipes[0];

        Actual(recipe, "Mo").Should().BeApproximately(0.05, 0.0001);
        recipe.Warnings.Should().BeEmpty();
    }

    /// <summary>
    /// A tenth of next to nothing is no measure: without other nitrogen, clean water would be over it.
    /// </summary>
    [Theory]
    [InlineData(0.05, 0)]
    [InlineData(0.99, 0)]
    [InlineData(1.01, 1)]
    [Trait("Category", "Unit")]
    public void Check_ATraceOfAmmonium_IsNotWarnedAbout(double ammonium, int warnings)
    {
        RecipeLimits.Default.Check(new WaterProfileBuilder().AddAmmonium(ammonium).Build().AsPpm()).Should().HaveCount(warnings);
    }
}
