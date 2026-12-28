namespace SYT.NPKTools.Recipes;

/// <summary>
/// What <see cref="RecipeFinder.Find"/> found.
/// </summary>
/// <param name="Outcome">Whether there is a recipe, and if not, why.</param>
/// <param name="Recipes">
/// The recipe, first. When it is <see cref="RecipeStatus.Exact"/> it is followed by the other exact recipes that do
/// without one of its salts, lightest first. Empty unless <paramref name="Outcome"/> is
/// <see cref="RecipeOutcome.Found"/>.
/// </param>
/// <param name="Unsupplied">
/// The elements the water leaves short of the target that no usable salt carries. A salt that is there for a
/// micronutrient the target does not name is not usable: sulfur is unsupplied when all there is of it is iron sulfate
/// and no iron was asked for. A recipe can still be found without them, and is then
/// <see cref="RecipeStatus.Approximate"/>.
/// </param>
/// <param name="OutOfReach">
/// Those of N, P, K, Ca and Mg that a salt does carry, but so little of, next to what else is in it, that not even
/// half of what is short can be made up without taking another of the five as far over: the 0.3 % of magnesium in a
/// complete feed, say. The same goes for one the <see cref="RecipeLimits"/> hold back that far: potassium when
/// potassium chloride is all there is of it. The recipe balances the others and leaves these short. What is missing is
/// a better source.
/// </param>
/// <param name="InWater">
/// What the water and the acid hold before any salt goes in, against the target. Look here for an element that is
/// already over: no salt can bring it down.
/// </param>
/// <param name="WaterWarnings">
/// What the water and the acid alone hold more of than the <see cref="RecipeLimits"/> allow. It is there with
/// <see cref="RecipeOutcome.NothingToAdd"/> too, when there is no recipe to carry a warning.
/// </param>
public sealed record RecipeResult(
    RecipeOutcome Outcome,
    IReadOnlyList<Recipe> Recipes,
    IReadOnlyList<string> Unsupplied,
    IReadOnlyList<string> OutOfReach,
    IReadOnlyList<RecipeElement> InWater,
    IReadOnlyList<LimitWarning> WaterWarnings);

/// <summary>
/// How a search for a recipe ended.
/// </summary>
public enum RecipeOutcome
{
    /// <summary>There is a recipe. Its <see cref="Recipe.Status"/> says how close it comes.</summary>
    Found,

    /// <summary>
    /// The water, with the acid if there is any, already holds everything the target asks for. It can hold far more:
    /// see <see cref="RecipeResult.InWater"/>.
    /// </summary>
    NothingToAdd,

    /// <summary>
    /// Something is short and no salt brings the solution closer to the target. <see cref="RecipeResult.Unsupplied"/>
    /// and <see cref="RecipeResult.OutOfReach"/> name what the shelf lacks; when both are empty, the salts that would
    /// help carry more of something else than they put right, or more than the <see cref="RecipeLimits"/> allow.
    /// </summary>
    Impossible,
}
