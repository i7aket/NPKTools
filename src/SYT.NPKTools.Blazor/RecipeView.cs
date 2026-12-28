using SYT.NPKTools.Concentrates;
using SYT.NPKTools.Fertilizers;
using SYT.NPKTools.Nutrients;
using SYT.NPKTools.Recipes;

namespace SYT.NPKTools.Blazor;

/// <summary>
/// One recipe, with everything the page shows about it already computed.
/// </summary>
/// <param name="Found">The recipe: the salts, what the reservoir then holds, and how far off the target it is.</param>
/// <param name="Ratios">The ratios the mix is judged by.</param>
/// <param name="Ions">Charge balance, and the acid the recipe itself contributes.</param>
/// <param name="Conductivity">The EC a meter should read, with the bicarbonate the acid leaves.</param>
/// <param name="Concentrate">The A/B split, or null when no concentrate was asked for.</param>
/// <param name="ScaleGrams">The smallest step the grower's scales show, in grams.</param>
public sealed record RecipeView(
    Recipe Found,
    NutrientRatios Ratios,
    IonBalance Ions,
    ConductivityEstimate Conductivity,
    ConcentratePlan? Concentrate,
    double ScaleGrams)
{
    /// <summary>
    /// How far from a meter's reading the EC can be, as a fraction. See <see cref="ConductivityEstimate"/> for the
    /// published solutions it comes from.
    /// </summary>
    public const double EcMargin = 0.10;

    /// <summary>
    /// The elements every plant needs. Chlorine and nickel are left out: plants need so little that tap water and
    /// the impurities in the salts are not worth a warning about.
    /// </summary>
    private static readonly string[] Essential = [.. ElementGroups.Macro, "Fe", "Mn", "Zn", "Cu", "B", "Mo"];

    /// <summary>The salts and their weights.</summary>
    public Solution Mix => Found.Mix;

    /// <summary>What the reservoir holds: the salts, the source water and the acid together.</summary>
    public Ppm InTank => Found.InTank;

    /// <summary>The bottles for what is too little to weigh for one reservoir.</summary>
    public IReadOnlyList<StockBottle> Bottles { get; } = StockBottle.For(Found.Mix, ScaleGrams);

    /// <summary>The salts to weigh for the reservoir itself.</summary>
    public IEnumerable<Fertilizer> Weighed => Mix.Where(salt => !Bottles.Any(bottle => bottle.Salts.Contains(salt)));

    /// <summary>The ones among <see cref="Weighed"/> that the scales show too coarsely all the same.</summary>
    public IEnumerable<Fertilizer> TooLittleToWeigh => Weighed.Where(salt => StockBottle.IsTooLittle(salt.Weight.Value, ScaleGrams));

    /// <summary>
    /// The nutrients plants need that this solution has none of, because nobody asked for them.
    /// </summary>
    public IEnumerable<string> Absent => Essential.Except(Found.Elements.Select(element => element.Element));
}
