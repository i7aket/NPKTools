using SYT.NPKTools.Internal;
using SYT.NPKTools.Nutrients;

namespace SYT.NPKTools.Recipes;

/// <summary>
/// How much of what can harm a crop <see cref="RecipeFinder"/> lets into a solution.
/// </summary>
/// <remarks>
/// <para>
/// All of them are for the finished solution: the salts, the source water and the acid together. The first two are
/// ceilings no recipe goes over for the sake of a target. What the water brings cannot be taken out, so where it is over
/// already, the salts add no chloride, and no more than <see cref="AmmoniumShare"/> of their own nitrogen as ammonium.
/// </para>
/// <para>
/// The others are for micronutrients, and going over them is a warning in <see cref="Recipe.Warnings"/>: a complete
/// feed brings what it brings, and only the grower knows whether there is another bag. Of two equally close recipes
/// the finder takes the one that stays under.
/// </para>
/// <para>
/// Crops differ, and these are not a promise for any one of them. Set your own where you know better;
/// <see cref="double.PositiveInfinity"/> switches a limit off, and 1 does for the share.
/// </para>
/// </remarks>
public sealed record RecipeLimits
{
    /// <summary>
    /// The ammonium and amide nitrogen, in ppm, up to which their share is not worth a warning. A guideline without a
    /// source: a share needs some nitrogen to be a share of, and clean tap water has almost none.
    /// </summary>
    private const double AmmoniumTrace = 1;

    /// <summary>Gets the limits used unless a request brings its own.</summary>
    public static RecipeLimits Default { get; } = new();

    /// <summary>
    /// Gets the largest part of the nitrogen that may be ammonium and amide (urea) together. 0.10 by default.
    /// </summary>
    /// <remarks>
    /// The middle of the range in the Eurofins <i>Manual Nutrient Solutions</i>: "the proportion of ammonium cations
    /// should be limited to 5-15% of the total nitrogen in the solution"
    /// (https://cdnmedia.eurofins.com/european-west/media/953249/160825_manual_nutrient_solutions_digital_en.pdf).
    /// Counting urea along with ammonium is a guideline of this library, without a source, and so is not warning about
    /// 1 ppm of the two or less.
    /// </remarks>
    public double AmmoniumShare { get; init; } = 0.10;

    /// <summary>
    /// Gets the most chloride the salts may bring the solution to, in ppm. 35 by default. A target for chloride
    /// replaces it.
    /// </summary>
    /// <remarks>
    /// 1 mmol/L, the most the Eurofins manual puts into a feed on substrate, and it does so for tomato and gerbera. It is
    /// a cautious figure, not the point where harm begins: the same manual tolerates several times that around the roots.
    /// </remarks>
    public double Chloride { get; init; } = 35;

    /// <summary>Gets the iron to warn above, in ppm. 5 by default.</summary>
    /// <remarks>
    /// FAO Irrigation and Drainage Paper 29, table 21, and the note to its table 24: above it iron "may cause nutritional
    /// imbalances in certain crops" (https://www.fao.org/3/T0234E/T0234E06.htm).
    /// </remarks>
    public double Iron { get; init; } = 5;

    /// <summary>Gets the manganese to warn above, in ppm. 2 by default.</summary>
    /// <remarks>
    /// A guideline: the top of the range found in most nutrient solutions, 0.5 to 2 ppm (Jones 2005, in Oklahoma State
    /// fact sheet HLA-6442). FAO 29 calls manganese toxic to some crops "at a few-tenths to a few mg/l", but in acid soils.
    /// </remarks>
    public double Manganese { get; init; } = 2;

    /// <summary>Gets the zinc to warn above, in ppm. 2 by default.</summary>
    /// <remarks>
    /// FAO 29, table 21, for irrigation water: "toxic to many plants at widely varying concentrations", and more so below
    /// pH 6, where nutrient solutions are kept. The Eurofins manual feeds no more than 0.46 ppm.
    /// </remarks>
    public double Zinc { get; init; } = 2;

    /// <summary>Gets the copper to warn above, in ppm. 0.2 by default.</summary>
    /// <remarks>FAO 29, table 21: "toxic to a number of plants at 0.1 to 1.0 mg/l in nutrient solutions".</remarks>
    public double Copper { get; init; } = 0.2;

    /// <summary>Gets the boron to warn above, in ppm. 1 by default.</summary>
    /// <remarks>
    /// FAO 29, section 4.1.3: for some crops "1 to 2 mg/l may be toxic" (https://www.fao.org/3/T0234E/T0234E05.htm). Its
    /// table 16 puts strawberry and beans below 1, cucumber and pepper at 1 to 2, lettuce and tomato higher.
    /// </remarks>
    public double Boron { get; init; } = 1;

    /// <summary>Gets the molybdenum to warn above, in ppm. 0.15 by default.</summary>
    /// <remarks>
    /// A guideline, not a toxic level, for which no source was found: the most the Eurofins manual accepts around the
    /// roots is 0.144 ppm, in lettuce. FAO's 0.01 protects livestock on irrigated pasture.
    /// </remarks>
    public double Molybdenum { get; init; } = 0.15;

    /// <summary>
    /// Gets the limit for each micronutrient that has one.
    /// </summary>
    internal IEnumerable<(string Element, double Limit)> Micronutrients =>
    [
        (Names.Fe, Iron), (Names.Cu, Copper), (Names.Mn, Manganese), (Names.Zn, Zinc), (Names.B, Boron), (Names.Mo, Molybdenum),
    ];

    /// <summary>
    /// Says what a solution holds too much of, whatever it was mixed from.
    /// </summary>
    /// <param name="solution">The finished solution, or the source water on its own.</param>
    /// <returns>One line per limit that is exceeded, nitrogen and chloride first.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="solution"/> is null.</exception>
    public IReadOnlyList<LimitWarning> Check(Ppm solution)
    {
        ArgumentNullException.ThrowIfNull(solution);

        double reduced = solution.Nitrogen.Ammonium + solution.Nitrogen.Amine;
        IEnumerable<LimitWarning> all =
        [
            .. reduced > AmmoniumTrace ? [new LimitWarning(Names.N, reduced, AmmoniumShare * solution.Nitrogen.Value)] : Array.Empty<LimitWarning>(),
            new(Names.Cl, solution.Chlorine.Value, Chloride),
            .. Micronutrients.Select(micro => new LimitWarning(micro.Element, RecipeFinder.PpmOf(solution, micro.Element), micro.Limit)),
        ];

        // A recipe may go right up to a limit, so what is compared is not finer than the solver.
        return [.. all.Where(line => line.Actual > line.Limit * (1 + Recipe.ExactTolerance))];
    }
}

/// <summary>
/// One of the <see cref="RecipeLimits"/> a solution is over.
/// </summary>
/// <param name="Element">
/// The element's symbol. For nitrogen, the figures are of its ammonium and amide forms, not of all the nitrogen.
/// </param>
/// <param name="Actual">What the solution holds, in ppm.</param>
/// <param name="Limit">The most it should hold, in ppm.</param>
public sealed record LimitWarning(string Element, double Actual, double Limit);
