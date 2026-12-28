using SYT.NPKTools.Fertilizers;
using SYT.NPKTools.Nutrients;

namespace SYT.NPKTools.Recipes;

/// <summary>
/// What <see cref="RecipeFinder"/> needs to know: the solution you want and what you have to make it from.
/// </summary>
public sealed record RecipeRequest
{
    /// <summary>
    /// Gets the profile wanted in the finished solution, and the volume of water it is for.
    /// </summary>
    /// <remarks>
    /// Give the whole target, not one already passed through <see cref="PpmTargetExtensions.AdjustFor"/>: the finder
    /// deducts <see cref="Water"/> and <see cref="Acid"/> itself. An element in <see cref="PpmTarget.Unset"/> is
    /// left free and reported; an element set to zero keeps every salt that carries it out of the recipe.
    /// </remarks>
    public required PpmTarget Target { get; init; }

    /// <summary>
    /// Gets the salts on hand, macro and micro together. Their weights are ignored.
    /// </summary>
    public required IReadOnlyList<Fertilizer> Fertilizers { get; init; }

    /// <summary>
    /// Gets what the source water already contains. Pure water by default.
    /// </summary>
    public WaterProfile Water { get; init; } = WaterProfile.Pure;

    /// <summary>
    /// Gets the acid that goes into the same water, if any. What it carries counts towards the target.
    /// </summary>
    public AcidPlan? Acid { get; init; }

    /// <summary>
    /// Gets how much ammonium, chloride and micronutrients the recipe may hold. <see cref="RecipeLimits.Default"/> unless set.
    /// </summary>
    public RecipeLimits Limits { get; init; } = RecipeLimits.Default;
}
