using SYT.NPKTools.Nutrients;

namespace SYT.NPKTools.Recipes;

/// <summary>
/// One recipe, and how close it comes to what was asked for.
/// </summary>
/// <param name="Mix">What to weigh out, and for how much water.</param>
/// <param name="InTank">What the finished solution holds: the salts, the source water and the acid together.</param>
/// <param name="Elements">
/// Every element that was asked for or is present, in the order of <see cref="ElementGroups.All"/>. One that arrives
/// uninvited, such as the copper in a complete feed, is listed without a target.
/// </param>
/// <param name="Warnings">
/// What <paramref name="InTank"/> holds more of than the <see cref="RecipeLimits"/> allow, asked for or not. An
/// <see cref="RecipeStatus.Exact"/> recipe can have warnings too: show them before anything is weighed out.
/// </param>
public sealed record Recipe(Solution Mix, Ppm InTank, IReadOnlyList<RecipeElement> Elements, IReadOnlyList<LimitWarning> Warnings)
{
    /// <summary>
    /// The largest miss that still counts as exact: a tenth of a percent. A guideline, finer than kitchen or
    /// laboratory weighing of these salts, and coarser than the arithmetic.
    /// </summary>
    public const double ExactTolerance = 0.001;

    /// <summary>
    /// Gets the largest miss among all the elements with a target, as a fraction: 0.088 is 8.8 %, over or under.
    /// </summary>
    /// <remarks>
    /// It covers sulfur and the micronutrients too, so a complete feed that overshoots copper says so here even when
    /// N, P, K, Ca and Mg are exact.
    /// </remarks>
    public double WorstDeviation => Elements.Max(element => Math.Abs(element.Deviation ?? 0));

    /// <summary>Gets whether every element with a target is met.</summary>
    public RecipeStatus Status => WorstDeviation <= ExactTolerance ? RecipeStatus.Exact : RecipeStatus.Approximate;
}

/// <summary>
/// One element of a finished solution against its target.
/// </summary>
/// <param name="Element">The element's symbol.</param>
/// <param name="Target">The target in ppm, or null when the target did not mention the element.</param>
/// <param name="Actual">What the finished solution holds, in ppm.</param>
public sealed record RecipeElement(string Element, double? Target, double Actual)
{
    /// <summary>
    /// Gets the miss as a fraction of the target, negative when short. Null without a target, and for a target of
    /// zero: the recipe adds none of that element, so whatever is there came with the water.
    /// </summary>
    public double? Deviation => Target > 0 ? Actual / Target - 1 : null;
}

/// <summary>
/// How close a recipe comes to its target.
/// </summary>
public enum RecipeStatus
{
    /// <summary>Every element with a target is within <see cref="Recipe.ExactTolerance"/> of it.</summary>
    Exact,

    /// <summary>At least one element misses. <see cref="Recipe.Elements"/> says which and by how much.</summary>
    Approximate,
}
