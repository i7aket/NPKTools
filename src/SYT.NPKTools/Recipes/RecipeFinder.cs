using SYT.NPKTools.Fertilizers;
using SYT.NPKTools.Internal;
using SYT.NPKTools.Nutrients;
using SYT.NPKTools.Optimization;

namespace SYT.NPKTools.Recipes;

/// <summary>
/// Finds the recipe that comes closest to a target with the salts on hand, macro and micro in one problem.
/// </summary>
/// <remarks>
/// <para>
/// Four linear programs in a row, each keeping what the ones before it achieved:
/// </para>
/// <list type="number">
/// <item>
/// make the largest relative miss among N, P, K, Ca and Mg as small as it can be, leaving aside what the water is
/// already over by and what is <see cref="RecipeResult.OutOfReach"/>: nothing on the shelf can mend either;
/// </item>
/// <item>make the sum of the relative misses of everything in the target but sulfur as small as it can be;</item>
/// <item>if sulfur is in the target, come as close to it as the first two allow;</item>
/// <item>weigh out as little as possible.</item>
/// </list>
/// <para>
/// Unlike <see cref="IFertilizerOptimizationService"/> it does not give up when the target is out of reach. It
/// returns the nearest mix and says how far off every element is, so read <see cref="Recipe.Status"/> before using
/// a recipe.
/// </para>
/// <para>
/// <b>There are no safety limits yet.</b> An element the target leaves out is unconstrained: with potassium chloride
/// on the shelf the lightest recipe can hold some 200 ppm of chloride, with ammonium salts or urea a fifth
/// of the nitrogen or more can be ammonium or amide, and with iron sulfate as the only sulfur source a sulfur
/// target alone brings iron in toxic amounts. Until limits exist, leave such salts off the shelf, or set the element
/// to zero.
/// </para>
/// <para>
/// <b>A micronutrient the target does name is not capped either</b> when its salt also carries N, P, K, Ca or Mg.
/// Those five come first, so the salt is used as a source of them: copper nitrate, asked for 0.05 ppm of copper, can
/// bring 44 ppm, which is toxic. Zero is no help for an element you want. Take a sulfate or a chelate that carries
/// none of the five, or leave that salt off the shelf.
/// </para>
/// <para>
/// All of it is reported in <see cref="Recipe.Elements"/> and <see cref="Recipe.InTank"/>: check every element there.
/// </para>
/// </remarks>
public static class RecipeFinder
{
    /// <summary>
    /// What a whole target counts as: misses are solved for in thousandths. The solver's tolerances are absolute, and
    /// counted as fractions the smallest figures here come so close to them that it rejects some of its own answers.
    /// </summary>
    private const double Whole = 1000;

    /// <summary>
    /// How far a later step may give way on what an earlier one achieved: a ten-thousandth of a percent of a target.
    /// Without it, rounding in the solver would make the next step infeasible.
    /// </summary>
    private const double Slack = 1e-6 * Whole;

    /// <summary>
    /// A salt that gives less than this of every target is a remnant of <see cref="Slack"/>, not a dose.
    /// </summary>
    private const double Speck = 10 * Slack;

    /// <summary>
    /// The part of a shortage a shelf must be able to make up, before it takes another element as far over, for that
    /// element to be balanced with the others. A guideline without a source: past a half, the other one goes over by
    /// more than this one gains.
    /// </summary>
    private const double WorthChasing = 0.5;

    private const string WorstMiss = "worst";

    private static readonly PpmCalculationService Calculator = new();
    private static readonly OptimizationProblemMapper Mapper = new();

    /// <summary>
    /// Where each element is found in a target and in a solution.
    /// </summary>
    private static readonly Dictionary<string, (Func<PpmTarget, double> Target, Func<Ppm, double> Ppm)> Values = new()
    {
        [Names.N] = (target => target.N.Value, ppm => ppm.Nitrogen.Value),
        [Names.P] = (target => target.P.Value, ppm => ppm.Phosphorus.Value),
        [Names.K] = (target => target.K.Value, ppm => ppm.Potassium.Value),
        [Names.Ca] = (target => target.Ca.Value, ppm => ppm.Calcium.Value),
        [Names.Mg] = (target => target.Mg.Value, ppm => ppm.Magnesium.Value),
        [Names.S] = (target => target.S.Value, ppm => ppm.Sulfur.Value),
        [Names.Fe] = (target => target.Fe.Value, ppm => ppm.Iron.Value),
        [Names.Cu] = (target => target.Cu.Value, ppm => ppm.Copper.Value),
        [Names.Mn] = (target => target.Mn.Value, ppm => ppm.Manganese.Value),
        [Names.Zn] = (target => target.Zn.Value, ppm => ppm.Zinc.Value),
        [Names.B] = (target => target.B.Value, ppm => ppm.Boron.Value),
        [Names.Mo] = (target => target.Mo.Value, ppm => ppm.Molybdenum.Value),
        [Names.Si] = (target => target.Si.Value, ppm => ppm.Silicon.Value),
        [Names.Se] = (target => target.Se.Value, ppm => ppm.Selenium.Value),
        [Names.Cl] = (target => target.Cl.Value, ppm => ppm.Chlorine.Value),
        [Names.Na] = (target => target.Na.Value, ppm => ppm.Sodium.Value),
    };

    /// <summary>
    /// Finds the closest recipe, and when it is exact, the other exact ones that do without one of its salts.
    /// </summary>
    /// <param name="request">The target, the salts on hand, and the water they go into.</param>
    /// <param name="solver">The linear solver to use. Defaults to <see cref="SimplexOptimizationSolver"/>.</param>
    /// <param name="cancellationToken">Token used to cancel the search.</param>
    /// <returns>The recipes, or the reason there are none.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> or a part of it is null.</exception>
    /// <exception cref="ArgumentException">Thrown when a target is not a finite number.</exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when two fertilizers share an identifier, or when the solver fails at the first step, which always has an
    /// answer.
    /// </exception>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is signalled.</exception>
    public static RecipeResult Find(
        RecipeRequest request,
        IOptimizationProblemSolver? solver = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Target);
        ArgumentNullException.ThrowIfNull(request.Fertilizers);
        ArgumentNullException.ThrowIfNull(request.Water);

        if (request.Fertilizers.DistinctBy(salt => salt.RefId.Value).Count() != request.Fertilizers.Count)
        {
            throw new InvalidOperationException("Two fertilizers share an identifier.");
        }

        Dictionary<string, double> target = ElementGroups.All
            .Where(element => !request.Target.Unset.Contains(element))
            .ToDictionary(element => element, element => Values[element].Target(request.Target));
        if (!target.Values.All(double.IsFinite))
        {
            throw new ArgumentException("Every target must be a finite number.", nameof(request));
        }

        Search search = new(request, target, solver ?? new SimplexOptimizationSolver(), cancellationToken);

        List<string> missing = [.. target.Keys.Where(search.IsShort)];
        if (missing.Count == 0)
        {
            return new RecipeResult(RecipeOutcome.NothingToAdd, [], [], [], search.InWater);
        }

        // Salts never take anything out, so "none of this element" means none of the salts that carry it.
        List<Fertilizer> salts =
        [
            .. request.Fertilizers
                .Distinct<Fertilizer>(new FertilizerAttributesComparer())
                .Where(salt => !target.Any(wanted => wanted.Value == 0 && Search.Content(salt, wanted.Key) > 0)),
        ];
        List<string> unsupplied = [.. missing.Where(element => !Search.IsCarried(salts, element))];
        if (unsupplied.Count == missing.Count)
        {
            return new RecipeResult(RecipeOutcome.Impossible, [], unsupplied, [], search.InWater);
        }

        Solution mix = search.Solve(salts, out List<string> hopeless)
                       ?? throw new InvalidOperationException("The solver found no answer to a problem that has one.");
        List<string> outOfReach = [.. hopeless.Intersect(missing).Except(unsupplied)];
        if (mix.Count == 0)
        {
            return new RecipeResult(RecipeOutcome.Impossible, [], unsupplied, outOfReach, search.InWater);
        }

        // Only an exact recipe has alternatives worth offering: from an approximate one, taking a salt away can only
        // move it further off. Left out: an alternative the solver fails on, and an empty one, where the rest is of no use.
        Recipe best = search.Describe(mix);
        IEnumerable<Recipe> alternatives = best.Status == RecipeStatus.Exact
            ? mix
                .Select(used => search.Solve([.. salts.Where(salt => salt.RefId != used.RefId)], out _))
                .OfType<Solution>()
                .Where(alternative => alternative.Count > 0)
                .Select(search.Describe)
                .Where(recipe => recipe.Status == RecipeStatus.Exact)
                .OrderBy(recipe => recipe.Mix.Sum(salt => salt.Weight.Value))
            : [];

        return new RecipeResult(
            RecipeOutcome.Found,
            [.. alternatives.Prepend(best).DistinctBy(recipe => string.Join('+', recipe.Mix.Select(salt => salt.RefId.Value).Order()))],
            unsupplied,
            outOfReach,
            search.InWater);
    }

    /// <summary>
    /// One request, solved for different sets of salts.
    /// </summary>
    private sealed class Search(
        RecipeRequest request,
        Dictionary<string, double> target,
        IOptimizationProblemSolver solver,
        CancellationToken cancellationToken)
    {
        private readonly WaterProfile _water = WithAcid(request.Water, request.Acid);

        public IReadOnlyList<RecipeElement> InWater => Compare(_water.AsPpm());

        /// <summary>
        /// The ppm of an element that one gram of a salt gives in one litre.
        /// </summary>
        public static double Content(Fertilizer salt, string element) =>
            Values[element].Ppm(Calculator.CalculatePpm([salt.With(new FertilizerWeight(1))]));

        public static bool IsCarried(IEnumerable<Fertilizer> salts, string element) =>
            salts.Any(salt => Content(salt, element) > 0);

        public bool IsShort(string element) =>
            Values[element].Ppm(_water.AsPpm()) < target[element] * (1 - Recipe.ExactTolerance);

        /// <summary>
        /// Runs the four steps. Empty when the best thing to do with these salts is to use none of them, null when
        /// the solver fails at the first step.
        /// </summary>
        /// <param name="salts">The salts to choose from.</param>
        /// <param name="outOfReach">N, P, K, Ca or Mg that is short and that these salts barely carry, or do not.</param>
        public Solution? Solve(List<Fertilizer> salts, out List<string> outOfReach)
        {
            outOfReach = [];
            if (salts.Count == 0)
            {
                return new Solution([], request.Target.Liters.Value);
            }

            Dictionary<string, double> variables = salts.ToDictionary(Id, _ => 0.0);
            List<OptimizationProblem.OptimizationConstraint> constraints = [];
            List<string> dosed = [.. target.Keys.Where(element => target[element] > 0)];

            // For every element: salts + water = target − short + over, all in thousandths of the target. A salt is
            // then counted in thousandths of a gram per litre.
            foreach (string element in dosed)
            {
                Dictionary<string, double> row = salts.ToDictionary(Id, salt => Content(salt, element) / target[element]);
                row[Short(element)] = 1;
                row[Over(element)] = -1;
                variables[Short(element)] = variables[Over(element)] = 0;

                constraints.Add(new()
                {
                    Name = element,
                    LowerBound = StillNeeded(element),
                    UpperBound = StillNeeded(element),
                    Coefficients = row,
                });
            }

            // What the water is over by is there whatever is mixed, so only what the salts add to it counts.
            List<string> macro = [.. dosed.Where(element => element is Names.N or Names.P or Names.K or Names.Ca or Names.Mg)];
            foreach (string element in macro)
            {
                variables[WorstMiss] = 0;
                constraints.Add(AtMostTheWorst(Over(element), allowance: Math.Max(0, -StillNeeded(element))));
            }

            // The same goes for a shortage these salts cannot mend. Letting it set the largest miss would leave the
            // others free to miss by as much, and a trace of magnesium in a feed would be chased by pouring in feed.
            // An element does no worse alone than together with the rest, so most need no problem of their own.
            Dictionary<string, OptimizationProblem.OptimizationConstraint> shortages =
                macro.ToDictionary(element => element, element => AtMostTheWorst(Short(element), allowance: 0));
            Dictionary<string, double>? together =
                macro.Count > 0 ? Minimize([WorstMiss], variables, [.. constraints, .. shortages.Values]) : null;
            List<string> hopeless =
            [
                .. macro.Where(element => IsHopeless(element, together)
                                          && IsHopeless(element, Minimize([WorstMiss], variables, [.. constraints, shortages[element]]))),
            ];
            constraints.AddRange(macro.Except(hopeless).Select(element => shortages[element]));
            outOfReach = hopeless;

            string[][] steps =
            [
                macro.Count > 0 ? [WorstMiss] : [],
                [.. dosed.Where(element => element != Names.S).SelectMany(Misses)],
                [.. dosed.Where(element => element == Names.S).SelectMany(Misses)],
                [.. salts.Select(Id)],
            ];

            Dictionary<string, double>? values = null;
            foreach (string[] step in steps.Where(step => step.Length > 0))
            {
                Dictionary<string, double>? refined = Minimize(step, variables, constraints);

                // Every step has an answer, so null is the solver's rounding: one random problem in 30,000. What the
                // earlier steps achieved still stands, and the misses are measured from the weights below.
                if (refined is null)
                {
                    break;
                }

                values = refined;

                constraints.Add(new()
                {
                    Name = $"step {constraints.Count}",
                    LowerBound = double.NegativeInfinity,
                    UpperBound = step.Sum(name => values[name]) + Slack,
                    Coefficients = step.ToDictionary(name => name, _ => 1.0),
                });
            }

            if (values is null)
            {
                return null;
            }

            Dictionary<string, double> doses = salts
                .Where(salt => dosed.Any(element => values[Id(salt)] * Content(salt, element) / target[element] > Speck))
                .ToDictionary(Id, salt => values[Id(salt)] / Whole);

            return doses.Count == 0
                ? new Solution([], request.Target.Liters.Value)
                : Mapper.CreateSolution(doses, request.Fertilizers, request.Target.Liters.Value);
        }

        // Measured from the weights rather than read off the solver, so it is what weighing them out gives.
        public Recipe Describe(Solution mix)
        {
            Ppm inTank = Calculator.CalculatePpm(mix, mix.WaterLiters).Plus(_water);

            return new Recipe(mix, inTank, Compare(inTank));
        }

        private RecipeElement[] Compare(Ppm solution) =>
        [
            .. from element in ElementGroups.All
               let wanted = target.TryGetValue(element, out double ppm) ? ppm : (double?)null
               let actual = Values[element].Ppm(solution)
               where wanted is not null || actual > 0
               select new RecipeElement(element, wanted, actual),
        ];

        /// <summary>What the water leaves to be added, in thousandths of the target. Negative when it is over.</summary>
        private double StillNeeded(string element) =>
            Whole * (1 - Values[element].Ppm(_water.AsPpm()) / target[element]);

        private bool IsHopeless(string element, Dictionary<string, double>? values) =>
            StillNeeded(element) > 0 && values?[WorstMiss] > (1 - WorthChasing) * StillNeeded(element) + Slack;

        private Dictionary<string, double>? Minimize(
            IEnumerable<string> sum,
            Dictionary<string, double> variables,
            List<OptimizationProblem.OptimizationConstraint> constraints)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return solver.Solve(new OptimizationProblem
            {
                Variables = variables,
                Constraints = constraints,
                Objective = new() { Coefficients = sum.ToDictionary(name => name, _ => 1.0) },
            });
        }

        private static OptimizationProblem.OptimizationConstraint AtMostTheWorst(string miss, double allowance) => new()
        {
            Name = $"{miss} {WorstMiss}",
            LowerBound = double.NegativeInfinity,
            UpperBound = allowance,
            Coefficients = new Dictionary<string, double> { [miss] = 1, [WorstMiss] = -1 },
        };

        // An acid's nutrient is in the reservoir exactly as the water's is.
        private static WaterProfile WithAcid(WaterProfile water, AcidPlan? acid)
        {
            double From(string element) => acid?.NutrientSymbol == element ? acid.NutrientPpm : 0;

            return new WaterProfile(
                new(water.Nitrogen.Nitrate + From(Names.N), water.Nitrogen.Ammonium, water.Nitrogen.Amine),
                new(water.Phosphorus.Value + From(Names.P)),
                water.Potassium, water.Calcium, water.Magnesium,
                new(water.Sulfur.Value + From(Names.S)),
                water.Iron, water.Copper, water.Manganese, water.Zinc, water.Boron, water.Molybdenum,
                water.Chlorine, water.Silicon, water.Selenium, water.Sodium);
        }

        private static string Id(Fertilizer salt) => salt.RefId.Value.ToString();

        private static string Short(string element) => element + " short";

        private static string Over(string element) => element + " over";

        private static string[] Misses(string element) => [Short(element), Over(element)];
    }
}
