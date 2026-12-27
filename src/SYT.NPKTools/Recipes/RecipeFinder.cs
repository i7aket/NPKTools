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
/// <item>make the largest relative miss among N, P, K, Ca and Mg as small as it can be;</item>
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
/// target alone brings iron in toxic amounts. All of it is reported in <see cref="Recipe.Elements"/> and <see cref="Recipe.InTank"/>.
/// Until limits exist, check those, leave such salts off the shelf, or set the element to zero.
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
            return new RecipeResult(RecipeOutcome.NothingToAdd, [], []);
        }

        // Salts never take anything out, so "none of this element" means none of the salts that carry it.
        List<Fertilizer> salts =
        [
            .. request.Fertilizers
                .Distinct<Fertilizer>(new FertilizerAttributesComparer())
                .Where(salt => !target.Any(wanted => wanted.Value == 0 && Search.Content(salt, wanted.Key) > 0)),
        ];
        List<string> unsupplied = [.. missing.Where(element => !Search.IsCarried(salts, element))];

        Recipe? best = unsupplied.Count < missing.Count ? search.Solve(salts) : null;
        if (best is null)
        {
            return new RecipeResult(RecipeOutcome.Impossible, [], unsupplied);
        }

        // Only an exact recipe has alternatives worth offering: from an approximate one, taking a salt away can only
        // move it further off.
        IEnumerable<Recipe> alternatives = best.Status == RecipeStatus.Exact
            ? best.Mix
                .Select(used => search.Solve([.. salts.Where(salt => salt.RefId != used.RefId)]))
                .OfType<Recipe>()
                .Where(recipe => recipe.Status == RecipeStatus.Exact)
                .OrderBy(recipe => recipe.Mix.Sum(salt => salt.Weight.Value))
            : [];

        return new RecipeResult(
            RecipeOutcome.Found,
            [.. alternatives.Prepend(best).DistinctBy(recipe => string.Join('+', recipe.Mix.Select(salt => salt.RefId.Value).Order()))],
            unsupplied);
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
        /// Runs the four steps. Null when the best thing to do with these salts is to use none of them.
        /// </summary>
        public Recipe? Solve(List<Fertilizer> salts)
        {
            if (salts.Count == 0)
            {
                return null;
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

                double stillNeeded = Whole * (1 - Values[element].Ppm(_water.AsPpm()) / target[element]);
                constraints.Add(new() { Name = element, LowerBound = stillNeeded, UpperBound = stillNeeded, Coefficients = row });
            }

            // An element no salt carries misses by the same amount whatever is mixed. Letting it set the largest miss
            // would leave the others free to miss by as much.
            List<string> balanced =
            [
                .. dosed.Where(element => element is Names.N or Names.P or Names.K or Names.Ca or Names.Mg
                                          && IsCarried(salts, element)),
            ];
            foreach (string element in balanced)
            {
                variables[WorstMiss] = 0;
                constraints.Add(new()
                {
                    Name = $"{element} {WorstMiss}",
                    LowerBound = double.NegativeInfinity,
                    UpperBound = 0,
                    Coefficients = new Dictionary<string, double>
                    {
                        [Short(element)] = 1,
                        [Over(element)] = 1,
                        [WorstMiss] = -1,
                    },
                });
            }

            string[][] steps =
            [
                balanced.Count > 0 ? [WorstMiss] : [],
                [.. dosed.Where(element => element != Names.S).SelectMany(Misses)],
                [.. dosed.Where(element => element == Names.S).SelectMany(Misses)],
                [.. salts.Select(Id)],
            ];

            Dictionary<string, double>? values = null;
            foreach (string[] step in steps.Where(step => step.Length > 0))
            {
                cancellationToken.ThrowIfCancellationRequested();

                Dictionary<string, double> objective = step.ToDictionary(name => name, _ => 1.0);
                Dictionary<string, double>? refined = solver.Solve(new OptimizationProblem
                {
                    Variables = variables,
                    Constraints = constraints,
                    Objective = new() { Coefficients = objective },
                });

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
                    Coefficients = objective,
                });
            }

            if (values is null)
            {
                throw new InvalidOperationException("The solver found no answer to a problem that has one.");
            }

            Solution mix = Mapper.CreateSolution(
                salts.ToDictionary(Id, salt => Math.Max(0, values[Id(salt)]) / Whole),
                request.Fertilizers,
                request.Target.Liters.Value);

            return mix.Count == 0 ? null : Describe(mix);
        }

        // Measured from the weights rather than read off the solver, so it is what weighing them out gives.
        private Recipe Describe(Solution mix)
        {
            Ppm inTank = Calculator.CalculatePpm(mix, mix.WaterLiters).Plus(_water);

            return new Recipe(mix, inTank,
            [
                .. from element in ElementGroups.All
                   let wanted = target.TryGetValue(element, out double ppm) ? ppm : (double?)null
                   let actual = Values[element].Ppm(inTank)
                   where wanted is not null || actual > 0
                   select new RecipeElement(element, wanted, actual),
            ]);
        }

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
