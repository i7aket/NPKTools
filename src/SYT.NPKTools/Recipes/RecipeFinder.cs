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
/// <b><see cref="RecipeLimits"/> come before all four.</b> Ammonium and amide nitrogen stay within a tenth of the
/// nitrogen and chloride within its ceiling, however much closer the target would be without that. Above the limits
/// for micronutrients there is a warning in <see cref="Recipe.Warnings"/>.
/// </para>
/// <para>
/// <b>The salt of a micronutrient is dosed for that micronutrient and nothing else.</b> Iron sulfate is not a source
/// of sulfur, nor copper nitrate of nitrogen: left to themselves the four steps would pour them in for it, and
/// bring 113 ppm of iron or 44 of copper. Such a salt stays out unless its element is in the target, and then gives what
/// the target asks and no more, before the first step, so that the trace of nitrogen in it cannot keep it out either.
/// A mix of several cannot meet each of them, so it is dosed for the smallest sum of their relative misses: that can
/// be more of one and less of another than the target asks, but never for the calcium or potassium in the mix.
/// A bag of N, P, K, Ca or Mg with micronutrients in it, such as a complete feed or calcium nitrate with
/// boron, takes part whole, whatever it brings.
/// </para>
/// <para>
/// Whatever is in the tank is in <see cref="Recipe.Elements"/> and <see cref="Recipe.InTank"/>. Sodium, silicon and
/// selenium have no limit, and neither do N, P, K, Ca, Mg and S beyond their targets.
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

    /// <summary>
    /// How much of a micronutrient there has to be in a salt, next to its N, P, K, Ca, Mg and other micronutrients
    /// together, for that micronutrient to be what the salt is for. A guideline without a source: the metal salts and
    /// chelates in the catalogue hold more of it than of the rest, 4-18-38 and calcium nitrate with boron a hundredth.
    /// </summary>
    private const double MainPart = 0.1;

    /// <summary>
    /// How many times at most a recipe is worked out, when its bags bring more of a micronutrient than was counted on.
    /// </summary>
    private const int MostRounds = 5;

    private const string WorstMiss = "worst";

    private static readonly string[] Balanced = [Names.N, Names.P, Names.K, Names.Ca, Names.Mg];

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
    /// <exception cref="ArgumentException">
    /// Thrown when a target is not a finite number, or a limit is negative or not a number.
    /// </exception>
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
        ArgumentNullException.ThrowIfNull(request.Limits);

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

        if (!request.Limits.Micronutrients.Select(micro => micro.Limit)
                .Append(request.Limits.AmmoniumShare).Append(request.Limits.Chloride).All(limit => limit >= 0))
        {
            throw new ArgumentException("Every limit must be zero or more.", nameof(request));
        }

        Search search = new(request, target, solver ?? new SimplexOptimizationSolver(), cancellationToken);

        List<string> missing = [.. target.Keys.Where(search.IsShort)];
        if (missing.Count == 0)
        {
            return new RecipeResult(RecipeOutcome.NothingToAdd, [], [], [], search.InWater, search.WaterWarnings);
        }

        // Salts never take anything out, so "none of this element" means none of the salts that carry it. And one that
        // is there for a micronutrient has no business in a recipe that was not asked for it, nor has one that holds
        // nothing that was asked for: it could only be there to dilute the ammonium of the others.
        List<Fertilizer> salts =
        [
            .. request.Fertilizers
                .Distinct<Fertilizer>(new FertilizerAttributesComparer())
                .Where(salt => !target.Any(wanted => wanted.Value == 0 && Search.Content(salt, wanted.Key) > 0))
                .Where(salt => target.Any(wanted => wanted.Value > 0 && Search.Content(salt, wanted.Key) > 0))
                .Where(salt => Search.MainMicronutrients(salt) is var main && (main.Length == 0 || main.Any(target.ContainsKey))),
        ];
        List<string> unsupplied = [.. missing.Where(element => !Search.IsCarried(salts, element))];
        if (unsupplied.Count == missing.Count)
        {
            return new RecipeResult(RecipeOutcome.Impossible, [], unsupplied, [], search.InWater, search.WaterWarnings);
        }

        Solution mix = search.Solve(salts, out List<string> hopeless)
                       ?? throw new InvalidOperationException("The solver found no answer to a problem that has one.");

        List<string> outOfReach = [.. hopeless.Intersect(missing).Except(unsupplied)];
        if (mix.Count == 0)
        {
            return new RecipeResult(RecipeOutcome.Impossible, [], unsupplied, outOfReach, search.InWater, search.WaterWarnings);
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
            search.InWater,
            search.WaterWarnings);
    }

    /// <summary>The ppm of an element in a solution.</summary>
    internal static double PpmOf(Ppm solution, string element) => Values[element].Ppm(solution);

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

        public IReadOnlyList<LimitWarning> WaterWarnings => request.Limits.Check(_water.AsPpm());

        /// <summary>
        /// The ppm of an element that one gram of a salt gives in one litre.
        /// </summary>
        public static double Content(Fertilizer salt, string element) =>
            Values[element].Ppm(Calculator.CalculatePpm([salt.With(new FertilizerWeight(1))]));

        /// <summary>
        /// The micronutrients a salt is there for: none for a bag of N, P, K, Ca or Mg with a trace of them, and several
        /// for a mix of trace elements.
        /// </summary>
        public static string[] MainMicronutrients(Fertilizer salt)
        {
            double all = Balanced.Concat(ElementGroups.Micro).Sum(element => Content(salt, element));

            return [.. ElementGroups.Micro.Where(element => Content(salt, element) is > 0 and var ppm && ppm > MainPart * (all - ppm))];
        }

        public static bool IsCarried(IEnumerable<Fertilizer> salts, string element) =>
            salts.Any(salt => Content(salt, element) > 0);

        public bool IsShort(string element) =>
            Values[element].Ppm(_water.AsPpm()) < target[element] * (1 - Recipe.ExactTolerance);

        /// <summary>
        /// Finds the closest mix. Empty when the best thing to do with these salts is to use none of them, null when
        /// the solver fails at the first step.
        /// </summary>
        /// <param name="salts">The salts to choose from.</param>
        /// <param name="outOfReach">N, P, K, Ca or Mg that is short and that these salts barely carry, or do not.</param>
        public Solution? Solve(List<Fertilizer> salts, out List<string> outOfReach)
        {
            outOfReach = [];
            Solution? best = null;
            Dictionary<string, double> fromBags = [];

            // A feed in the mix can bring the micronutrient a salt was dosed for. How much is known only afterwards.
            for (int round = 0; round < MostRounds && SolveOnce(salts, fromBags, out List<string> hopeless) is { } mix; round++)
            {
                (best, outOfReach) = (mix, hopeless);

                Dictionary<string, double> brought = Micronutrients(salts).ToDictionary(
                    element => element, element => mix.Where(salt => !IsForMicronutrients(salt)).Sum(salt => Brings(salt, element)));
                if (!brought.Any(bags => IsDosedTwice(mix, bags.Key, bags.Value - fromBags.GetValueOrDefault(bags.Key))))
                {
                    break;
                }

                fromBags = brought;
            }

            return best;
        }

        /// <summary>
        /// Doses the salts of micronutrients, then runs the four steps.
        /// </summary>
        /// <param name="salts">The salts to choose from.</param>
        /// <param name="fromBags">What the other salts are counted on to bring of each micronutrient, in thousandths of the target.</param>
        /// <param name="outOfReach">As for <see cref="Solve"/>.</param>
        private Solution? SolveOnce(List<Fertilizer> salts, Dictionary<string, double> fromBags, out List<string> outOfReach)
        {
            outOfReach = [];
            if (salts.Count == 0)
            {
                return new Solution([], request.Target.Liters.Value);
            }

            Dictionary<string, double> variables = salts.ToDictionary(Id, _ => 0.0);
            List<OptimizationProblem.OptimizationConstraint> constraints = [];
            List<string> dosed = [.. target.Keys.Where(element => target[element] > 0)];
            foreach (string element in dosed)
            {
                AddMisses(element, StillNeeded(element), salts, variables, constraints);
            }

            AddChlorideCeiling(salts, constraints);
            string[] lacking = AddMicronutrientDoses(salts, fromBags, variables, constraints);

            // Ammonium in the water can be made up for with nitrate, but not by going over on nitrogen. Where that would
            // take more than the target has room for, the salts keep to the share among themselves.
            double share = request.Limits.AmmoniumShare;
            double room = share * _water.Nitrogen.Value - _water.Nitrogen.Ammonium - _water.Nitrogen.Amine;
            if (room < 0 || salts.Any(salt => OverTheShare(salt) > 0))
            {
                bool reachable = room >= 0
                    || (dosed.Contains(Names.N)
                        && Minimize([Over(Names.N)], variables, [.. constraints, AmmoniumCeiling(salts, room)]) is { } diluted
                        && diluted[Over(Names.N)] <= Math.Max(0, -StillNeeded(Names.N)) + Slack);
                constraints.Add(AmmoniumCeiling(salts, reachable ? room : 0));
            }

            // A micronutrient nobody asked for counts as missed by what it goes over its limit.
            List<string> unasked = AddUnaskedMicronutrients(salts, variables, constraints);

            // The doses come before everything else. The little N, P, K, Ca or Mg in those salts would otherwise decide
            // whether they are used at all.
            if (lacking.Length > 0 && Minimize(lacking, variables, constraints) is { } supplied)
            {
                constraints.Add(NoWorse(lacking, supplied, constraints.Count));
            }

            // What the water is over by is there whatever is mixed, so only what the salts add to it counts.
            List<string> macro = [.. dosed.Where(Balanced.Contains)];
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
                [.. dosed.Where(element => element != Names.S).SelectMany(Misses), .. unasked],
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

                constraints.Add(NoWorse(step, values, constraints.Count));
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

            return new Recipe(mix, inTank, Compare(inTank), request.Limits.Check(inTank));
        }

        /// <summary>
        /// For an element in the target: salts = still needed − short + over, all in thousandths of the target. A salt is
        /// then counted in thousandths of a gram per litre.
        /// </summary>
        private void AddMisses(
            string element,
            double needed,
            List<Fertilizer> salts,
            Dictionary<string, double> variables,
            List<OptimizationProblem.OptimizationConstraint> constraints)
        {
            Dictionary<string, double> row = salts.ToDictionary(Id, salt => Content(salt, element) / target[element]);
            row[Short(element)] = 1;
            row[Over(element)] = -1;
            variables[Short(element)] = variables[Over(element)] = 0;
            constraints.Add(new() { Name = element, LowerBound = needed, UpperBound = needed, Coefficients = row });
        }

        /// <summary>
        /// Chloride from the salts ≤ what the water leaves of the ceiling. A ceiling is in ppm, scaled by a hundred of them
        /// to the size of the other rows.
        /// </summary>
        private void AddChlorideCeiling(List<Fertilizer> salts, List<OptimizationProblem.OptimizationConstraint> constraints)
        {
            double ceiling = target.GetValueOrDefault(Names.Cl, request.Limits.Chloride);
            if (double.IsFinite(ceiling) && IsCarried(salts, Names.Cl))
            {
                constraints.Add(new()
                {
                    Name = "chloride ceiling",
                    LowerBound = double.NegativeInfinity,
                    UpperBound = Math.Max(0, ceiling - _water.Chlorine.Value) * Whole / 100,
                    Coefficients = salts.ToDictionary(Id, salt => Content(salt, Names.Cl) / 100),
                });
            }
        }

        /// <summary>
        /// Ammonium and amide ≤ share × all the nitrogen, with the water's on the right.
        /// </summary>
        /// <param name="salts">The salts to choose from.</param>
        /// <param name="room">
        /// How far the water is under the share, in ppm. Negative when it is over: the salts then have to bring enough
        /// nitrate to make up for it.
        /// </param>
        private OptimizationProblem.OptimizationConstraint AmmoniumCeiling(List<Fertilizer> salts, double room)
        {
            // With no bag of nitrate to dilute it, the drop of ammonium in ammonium molybdate does not count: it would
            // keep the molybdenum out. 1 % of a salt is 10 ppm.
            bool canDilute = salts.Any(salt => !IsForMicronutrients(salt) && OverTheShare(salt) < 0);

            return new()
            {
                Name = "ammonium ceiling",
                LowerBound = double.NegativeInfinity,
                UpperBound = room * Whole / 100,
                Coefficients = salts
                    .Where(salt => canDilute || !IsForMicronutrients(salt))
                    .ToDictionary(Id, salt => OverTheShare(salt) / 10),
            };
        }

        /// <summary>The ammonium and amide in a salt beyond the share of its own nitrogen, in percent of the salt.</summary>
        private double OverTheShare(Fertilizer salt) =>
            salt.Nitrogen.Ammonium + salt.Nitrogen.Amine - request.Limits.AmmoniumShare * salt.Nitrogen.Value;

        private static bool IsForMicronutrients(Fertilizer salt) => MainMicronutrients(salt).Length > 0;

        /// <summary>The micronutrients in the target that come from salts meant for micronutrients.</summary>
        private string[] Micronutrients(IEnumerable<Fertilizer> salts) =>
        [
            .. ElementGroups.Micro.Where(element =>
                target.GetValueOrDefault(element) > 0 && IsCarried(salts.Where(IsForMicronutrients), element)),
        ];

        /// <summary>
        /// Doses the salts of micronutrients on their own, for the smallest sum of misses, as if there were nothing else on
        /// the shelf. Together they then bring no more of any micronutrient than that takes.
        /// </summary>
        /// <returns>The variables for what a recipe has less of than those doses would give it.</returns>
        private string[] AddMicronutrientDoses(
            List<Fertilizer> salts,
            Dictionary<string, double> fromBags,
            Dictionary<string, double> variables,
            List<OptimizationProblem.OptimizationConstraint> constraints)
        {
            List<Fertilizer> sources = [.. salts.Where(IsForMicronutrients)];
            string[] elements = Micronutrients(sources);
            if (elements.Length == 0)
            {
                return [];
            }

            double Needed(string element) => StillNeeded(element) - fromBags.GetValueOrDefault(element);

            Dictionary<string, double> doseVariables = sources.ToDictionary(Id, _ => 0.0);
            List<OptimizationProblem.OptimizationConstraint> doseConstraints = [];
            foreach (string element in elements)
            {
                AddMisses(element, Needed(element), sources, doseVariables, doseConstraints);
            }

            AddChlorideCeiling(sources, doseConstraints);
            List<string> unasked = AddUnaskedMicronutrients(sources, doseVariables, doseConstraints);
            Dictionary<string, double>? doses = Minimize([.. elements.SelectMany(Misses), .. unasked], doseVariables, doseConstraints);

            foreach (string element in elements)
            {
                // Should the solver fail, nothing goes over and nothing is asked for: a mix stops at the first element it meets.
                constraints.Add(new()
                {
                    Name = $"{element} dose",
                    LowerBound = double.NegativeInfinity,
                    UpperBound = Math.Max(0, Needed(element) + (doses?[Over(element)] ?? 0)),
                    Coefficients = sources.ToDictionary(Id, salt => Content(salt, element) / target[element]),
                });

                variables[Lacking(element)] = 0;
                constraints.Add(new()
                {
                    Name = $"{element} supply",
                    LowerBound = double.NegativeInfinity,
                    UpperBound = doses?[Short(element)] ?? Math.Max(0, StillNeeded(element)),
                    Coefficients = new Dictionary<string, double> { [Short(element)] = 1, [Lacking(element)] = -1 },
                });
            }

            return [.. elements.Select(Lacking)];
        }

        /// <summary>
        /// Whether a mix is over on a micronutrient that its bags bring more of than its salts were dosed for.
        /// </summary>
        private bool IsDosedTwice(Solution mix, string element, double uncounted) =>
            uncounted > Whole * Recipe.ExactTolerance
            && mix.Any(salt => IsForMicronutrients(salt) && Content(salt, element) > 0)
            && mix.Sum(salt => Brings(salt, element)) > StillNeeded(element) + Whole * Recipe.ExactTolerance;

        private double Brings(Fertilizer salt, string element) =>
            Whole * Content(salt, element) * salt.Weight.Value / request.Target.Liters.Value / target[element];

        /// <summary>
        /// For every micronutrient the target leaves out: salts − over ≤ what the limit leaves after the water, in
        /// thousandths of the limit.
        /// </summary>
        private List<string> AddUnaskedMicronutrients(
            List<Fertilizer> salts,
            Dictionary<string, double> variables,
            List<OptimizationProblem.OptimizationConstraint> constraints)
        {
            List<string> added = [];
            foreach ((string element, double limit) in request.Limits.Micronutrients)
            {
                if (target.ContainsKey(element) || limit == 0 || !double.IsFinite(limit) || !IsCarried(salts, element))
                {
                    continue;
                }

                Dictionary<string, double> row = salts.ToDictionary(Id, salt => Content(salt, element) / limit);
                row[Over(element)] = -1;
                variables[Over(element)] = 0;
                constraints.Add(new()
                {
                    Name = $"{element} limit",
                    LowerBound = double.NegativeInfinity,
                    UpperBound = Math.Max(0, Whole * (1 - Values[element].Ppm(_water.AsPpm()) / limit)),
                    Coefficients = row,
                });

                added.Add(Over(element));
            }

            return added;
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

            OptimizationProblem InOrder(IEnumerable<KeyValuePair<string, double>> columns) => new()
            {
                Variables = columns.ToDictionary(),
                Constraints = constraints,
                Objective = new() { Coefficients = sum.ToDictionary(name => name, _ => 1.0) },
            };

            // When rounding defeats the managed solver, taking the columns the other way round gets it past that.
            return solver.Solve(InOrder(variables)) ?? solver.Solve(InOrder(variables.Reverse()));
        }

        /// <summary>Holds the next problems to what a step achieved.</summary>
        private static OptimizationProblem.OptimizationConstraint NoWorse(string[] step, Dictionary<string, double> values, int number) => new()
        {
            Name = $"step {number}",
            LowerBound = double.NegativeInfinity,
            UpperBound = step.Sum(name => values[name]) + Slack,
            Coefficients = step.ToDictionary(name => name, _ => 1.0),
        };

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

        private static string Lacking(string element) => element + " lacking";

        private static string[] Misses(string element) => [Short(element), Over(element)];
    }
}
