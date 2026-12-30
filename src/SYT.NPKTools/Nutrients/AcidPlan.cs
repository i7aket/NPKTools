namespace SYT.NPKTools.Nutrients;

/// <summary>
/// How much acid a tank needs, and what the acid brings with it.
/// </summary>
public sealed record AcidPlan
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AcidPlan"/> record.
    /// </summary>
    /// <param name="milliequivalentsPerLiter">Acidity to add, in meq/L.</param>
    /// <param name="milliliters">Volume of the liquid acid, for the whole tank.</param>
    /// <param name="nutrientSymbol">The element the acid contributes.</param>
    /// <param name="nutrientPpm">How much of that element it contributes, in ppm.</param>
    /// <param name="remainingBicarbonate">The bicarbonate the acid leaves, in meq/L.</param>
    internal AcidPlan(
        double milliequivalentsPerLiter,
        double milliliters,
        string nutrientSymbol,
        double nutrientPpm,
        double remainingBicarbonate)
    {
        MilliequivalentsPerLiter = milliequivalentsPerLiter;
        Milliliters = milliliters;
        NutrientSymbol = nutrientSymbol;
        NutrientPpm = nutrientPpm;
        RemainingBicarbonate = remainingBicarbonate;
    }

    /// <summary>Gets the acidity to add, in milliequivalents per litre.</summary>
    public double MilliequivalentsPerLiter { get; }

    /// <summary>Gets the volume of liquid acid for the whole tank, in milliliters.</summary>
    public double Milliliters { get; }

    /// <summary>Gets the element symbol the acid contributes.</summary>
    public string NutrientSymbol { get; }

    /// <summary>
    /// Gets how much of that element the acid contributes, in ppm.
    /// </summary>
    /// <remarks>
    /// Subtract this from the target alongside the water. Nitric acid on moderately hard water carries
    /// around 29 ppm of nitrogen, a fifth of an ordinary target, and phosphoric acid can carry more
    /// phosphorus than the target asks for in total.
    /// </remarks>
    public double NutrientPpm { get; }

    /// <summary>
    /// Gets the bicarbonate still in the water after the acid, in milliequivalents per litre.
    /// </summary>
    /// <remarks>
    /// What to pass to <see cref="PpmExtensions.EstimateConductivity"/> for the acidified reservoir: the
    /// bicarbonate the acid neutralised no longer conducts. All of the water's alkalinity when no acid is needed.
    /// </remarks>
    public double RemainingBicarbonate { get; }
}
