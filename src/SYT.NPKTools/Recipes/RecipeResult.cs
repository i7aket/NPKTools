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
/// The elements the water leaves short of the target that no usable salt carries. A recipe can still be found
/// without them, and is then <see cref="RecipeStatus.Approximate"/>.
/// </param>
public sealed record RecipeResult(
    RecipeOutcome Outcome,
    IReadOnlyList<Recipe> Recipes,
    IReadOnlyList<string> Unsupplied);

/// <summary>
/// How a search for a recipe ended.
/// </summary>
public enum RecipeOutcome
{
    /// <summary>There is a recipe. Its <see cref="Recipe.Status"/> says how close it comes.</summary>
    Found,

    /// <summary>The water, with the acid if there is any, already holds everything the target asks for.</summary>
    NothingToAdd,

    /// <summary>
    /// Something is short and no salt brings the solution closer to the target. <see cref="RecipeResult.Unsupplied"/>
    /// names what the shelf lacks; when it is empty, the salts that would help carry more of something else than
    /// they put right.
    /// </summary>
    Impossible,
}
