using SYT.NPKTools.Fertilizers;
using SYT.NPKTools.Nutrients;
using SYT.NPKTools.Optimization;
using SYT.NPKTools.OrToolsOracle;
using SYT.NPKTools.Recipes;
using Xunit;

namespace SYT.NPKTools.OrTools.Tests;

/// <summary>
/// Runs <see cref="RecipeFinder"/> once on the managed simplex and once on OR-Tools and compares the optimum of every
/// step, and compares how close the recipes come with an independent prototype.
/// </summary>
/// <remarks>
/// Each solver carries its own optimum from one step to the next, so an error in an early step shows in the later ones
/// instead of being corrected. Optima are compared, not weights: a step can have several mixes that are equally good.
/// </remarks>
public class RecipeFinderEquivalenceTests
{
    private const string Micro = " Fe=2 Mn=0.5 Zn=0.3 B=0.3 Cu=0.05 Mo=0.05 L=100";

    private static readonly (string Macro, string Sulfur)[] Targets =
    [
        ("N=150 P=50 K=210 Ca=160 Mg=50", " S=65"),    // the calculator's opening target
        ("N=150 P=50 K=200 Ca=100 Mg=50", " S=60"),    // docs/guide.md
        ("N=168 P=31 K=273 Ca=180 Mg=48", " S=112"),   // Steiner
        ("N=210 P=31 K=234 Ca=200 Mg=48", " S=64"),    // Hoagland
        ("N=190 P=45 K=310 Ca=150 Mg=45", " S=80"),    // tomato
    ];

    private static readonly Dictionary<string, IReadOnlyList<Fertilizer>> Shelves = CreateShelves();

    private static Dictionary<string, IReadOnlyList<Fertilizer>> CreateShelves()
    {
        Fertilizer calciumNitrateBag = new FertilizerBuilder()
            .AddName("Calcium nitrate, greenhouse grade").AddNo3(14.4).AddNh4(1.1).AddCaNonChelated(19).Build();
        Fertilizer[] micro =
        [
            new FertilizerBuilder().AddName("Fe-DTPA 11%").AddFeDtpa(11).Build(),
            .. new FertilizerCollectionBuilder()
                .BoricAcid().SodiumMolybdate().CopperSulfate().ManganeseSulfate().ZincSulfate().Build(),
        ];
        Fertilizer[] four = [calciumNitrateBag, .. new FertilizerCollectionBuilder().PotassiumNitrate().Mkp().MagnesiumSulfate().Build(), .. micro];
        Fertilizer[] five = [.. four, .. new FertilizerCollectionBuilder().Sop().Build()];
        Fertilizer[] six = [.. five, .. new FertilizerCollectionBuilder().Mag().Build()];
        Fertilizer[] thirteen =
        [
            .. six,
            .. new FertilizerCollectionBuilder().Mop().CalciumChloride().CalciumMonobasicPhosphate().IronSulfate().Map()
                .AmmoniumSulfate().CalciumNitrateTetrahydrate().Build(),
        ];

        return new() { ["4 bags"] = four, ["5 bags"] = five, ["6 salts"] = six, ["13 salts"] = thirteen };
    }

    /// <summary>
    /// Pure water, and the four presets with and without nitric acid to pH 5.8: nine cases a target.
    /// </summary>
    private static IEnumerable<(string Name, WaterProfile Water, AcidPlan? Acid)> Waters()
    {
        yield return ("pure", WaterProfile.Pure, null);

        foreach (WaterPreset preset in WaterPreset.All)
        {
            WaterProfile water = preset.ToProfile();
            yield return (preset.Id, water, null);
            yield return (preset.Id + " + acid", water,
                AcidDose.Calculate(water.EstimatedAlkalinity(), 7.6, 5.8, Acid.Nitric60, 100));
        }
    }

    private static IEnumerable<(string Name, RecipeRequest Request)> Cases(string shelf, bool withSulfur) =>
        from target in Targets
        from water in Waters()
        select ($"{shelf}, {target.Macro}, {water.Name}", new RecipeRequest
        {
            Target = NpkTools.CreateTargetParser().Parse(target.Macro + (withSulfur ? target.Sulfur : "") + Micro),
            Fertilizers = Shelves[shelf],
            Water = water.Water,
            Acid = water.Acid,
        });

    /// <summary>
    /// 180 problems with sulfur left free, which has no sulfur step, and the same 180 with it set.
    /// </summary>
    [Theory]
    [InlineData("4 bags", false)]
    [InlineData("5 bags", false)]
    [InlineData("6 salts", false)]
    [InlineData("13 salts", false)]
    [InlineData("4 bags", true)]
    [InlineData("5 bags", true)]
    [InlineData("6 salts", true)]
    [InlineData("13 salts", true)]
    [Trait("Category", "Integration")]
    public void EveryStep_BothSolvers_ReachTheSameOptimum(string shelf, bool withSulfur)
    {
        int cases = 0;

        foreach ((string name, RecipeRequest request) in Cases(shelf, withSulfur))
        {
            (RecipeResult result, List<double> optima) = AssertSameOptima(request, name);
            int steps = withSulfur ? 4 : 3;
            Assert.True(optima.Count >= steps, $"{name}: only {optima.Count} steps were solved.");
            Assert.Empty(result.OutOfReach);

            // What the recipe reports is what the first step promised, in thousandths of a target, so nothing was
            // lost on the way to grams.
            Assert.Equal(optima[^steps] / 1000, WorstMissTheSaltsMake(result), 1e-5);

            // What the solver's slack leaves of a salt nobody needs is not something to weigh out.
            Assert.DoesNotContain(result.Recipes[0].Mix, salt => salt.Weight.Value < 0.001);
            cases++;
        }

        Assert.Equal(45, cases);
    }

    /// <summary>
    /// The counts an independent prototype in Python with HiGHS gave for the same problems.
    /// </summary>
    [Theory]
    [InlineData("6 salts", 37, 44)]
    [InlineData("5 bags", 26, 38)]
    [InlineData("4 bags", 0, 29)]
    [Trait("Category", "Integration")]
    public void WorstMiss_AcrossTargetsAndWaters_MatchesThePrototype(string shelf, int exact, int withinTenPercent)
    {
        double[] misses = [.. Cases(shelf, withSulfur: false).Select(c => WorstMacroMiss(RecipeFinder.Find(c.Request).Recipes[0]))];

        Assert.Equal(exact, misses.Count(miss => miss <= Recipe.ExactTolerance));
        Assert.Equal(withinTenPercent, misses.Count(miss => miss <= 0.10));
    }

    /// <summary>
    /// Shelves, targets and waters nobody would choose: complete feeds with traces of everything, demands for zero,
    /// elements left out, water already over the target.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void RandomProblems_BothSolvers_ReachTheSameOptimum()
    {
        int found = 0;

        for (int seed = 1; seed <= 500; seed++)
        {
            found += AssertSameOptima(RandomRequest(new Random(seed)), $"seed {seed}").Result.Outcome == RecipeOutcome.Found ? 1 : 0;
        }

        Assert.True(found > 300, $"Only {found} of the random problems had a recipe, so little was compared.");
    }

    private static RecipeRequest RandomRequest(Random random)
    {
        double Between(double low, double high) => Math.Round(low + random.NextDouble() * (high - low), 3);

        // Macronutrients in tens of percent; micronutrients either as a salt of their own or as a trace in a feed.
        List<Fertilizer> shelf = [];
        for (int i = random.Next(2, 16); i > 0; i--)
        {
            FertilizerBuilder salt = new FertilizerBuilder().AddName($"Synthetic {i}");
            int single = random.Next(3) == 0 ? random.Next(7) : -1;
            double Main(double chance) => single >= 0 || random.NextDouble() > chance ? 0 : Between(1, 45);
            double Micro(int micro) =>
                single == micro ? Between(5, 40)
                : single >= 0 || random.Next(5) > 0 ? 0
                : Between(0.005, 0.5);

            salt.AddNo3(Main(0.4)).AddNh4(Main(0.1)).AddP(Main(0.3)).AddK(Main(0.4)).AddCaNonChelated(Main(0.2))
                .AddMgNonChelated(Main(0.2)).AddS(Main(0.3)).AddCl(Main(0.1))
                .AddMnEdta(Micro(0)).AddZnEdta(Micro(1)).AddCuEdta(Micro(2)).AddMo(Micro(3)).AddFeEdta(Micro(4)).AddB(Micro(5))
                .AddSe(Micro(6));
            shelf.Add(salt.Build());
        }

        PpmTargetBuilder target = new();
        void Ask(Func<double, PpmTargetBuilder> add, double low, double high)
        {
            int kind = random.Next(10);
            if (kind > 1)
            {
                add(Between(low, high));
            }
            else if (kind == 1 && random.Next(3) == 0)
            {
                add(0);
            }
        }

        Ask(target.AddN, 20, 300);
        Ask(target.AddP, 5, 100);
        Ask(target.AddK, 20, 400);
        Ask(target.AddCa, 20, 250);
        Ask(target.AddMg, 5, 100);
        Ask(target.AddS, 5, 200);
        Ask(target.AddFe, 0.5, 6);
        Ask(target.AddMn, 0.1, 2);
        Ask(target.AddZn, 0.05, 1);
        Ask(target.AddB, 0.05, 1);
        Ask(target.AddCu, 0.01, 0.2);
        Ask(target.AddMo, 0.01, 0.2);
        Ask(target.AddSe, 0.005, 0.05);

        WaterProfile water = random.Next(2) == 0
            ? WaterProfile.Pure
            : WaterPreset.All[random.Next(WaterPreset.All.Count)].ToProfile(Between(0.2, 2));

        return new RecipeRequest { Target = target.Build(), Fertilizers = shelf, Water = water };
    }

    private static (RecipeResult Result, List<double> Optima) AssertSameOptima(RecipeRequest request, string name)
    {
        RecordingSolver simplex = new(new SimplexOptimizationSolver());
        RecordingSolver orTools = new(new GoogleOrToolsOptimizationSolver());

        RecipeResult result = RecipeFinder.Find(request, simplex);
        RecipeResult expected = RecipeFinder.Find(request, orTools);

        Assert.True(expected.Outcome == result.Outcome, $"{name}: OR-Tools {expected.Outcome}, simplex {result.Outcome}");

        // The first recipe only: the alternatives have a salt fewer. Which salts the first one uses can differ
        // between two equally good mixes, and that decides which alternatives are tried after it. In front of its
        // steps come the problems that dose the micronutrients and ask what is out of reach.
        List<double> optima = simplex.OfFirstRecipe();
        List<double> expectedOptima = orTools.OfFirstRecipe();
        Assert.True(expectedOptima.Count == optima.Count, $"{name}: OR-Tools solved {expectedOptima.Count} problems, simplex {optima.Count}");
        for (int i = 0; i < optima.Count; i++)
        {
            double scale = Math.Max(1, Math.Abs(expectedOptima[i]));
            Assert.True(Math.Abs(expectedOptima[i] - optima[i]) / scale < 1e-6,
                $"{name}, problem {i + 1}: OR-Tools {expectedOptima[i]}, simplex {optima[i]}");
        }

        Assert.True(expected.OutOfReach.SequenceEqual(result.OutOfReach),
            $"{name}: OR-Tools {string.Join(',', expected.OutOfReach)}, simplex {string.Join(',', result.OutOfReach)}");
        return (result, optima);
    }

    // Without what the water is over by, which no salt can mend and the first step leaves out.
    private static double WorstMissTheSaltsMake(RecipeResult result) => result.Recipes[0].Elements
        .Where(element => element.Element is "N" or "P" or "K" or "Ca" or "Mg")
        .Max(element => element.Deviation is > 0
            ? element.Deviation.Value - Math.Max(0, result.InWater.Single(e => e.Element == element.Element).Deviation!.Value)
            : -(element.Deviation ?? 0));

    private static double WorstMacroMiss(Recipe recipe) => recipe.Elements
        .Where(element => element.Element is "N" or "P" or "K" or "Ca" or "Mg")
        .Max(element => Math.Abs(element.Deviation ?? 0));

    /// <summary>
    /// Keeps the optimum of every problem that passes through, and how many salts it had to choose from.
    /// </summary>
    private sealed class RecordingSolver(IOptimizationProblemSolver inner) : IOptimizationProblemSolver
    {
        private readonly List<(double Optimum, int Salts)> _solved = [];

        // The doses of micronutrients are worked out from their own salts only, everything else from the whole shelf.
        public List<double> OfFirstRecipe() =>
            [.. _solved.Take(_solved.FindLastIndex(problem => problem.Salts == _solved.Max(p => p.Salts)) + 1).Select(problem => problem.Optimum)];

        public Dictionary<string, double>? Solve(OptimizationProblem problem)
        {
            // One the solver gives up on comes back with its columns the other way round.
            Dictionary<string, double>? values = inner.Solve(problem);
            if (values is not null)
            {
                _solved.Add((
                    problem.Objective.Coefficients.Sum(term => term.Value * values[term.Key]),
                    problem.Variables.Keys.Count(name => Guid.TryParse(name, out _))));
            }

            return values;
        }
    }
}
