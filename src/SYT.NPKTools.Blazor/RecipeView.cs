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
    /// <summary>Describes a recipe nothing else is known about: no concentrate, and scales that show a tenth of a gram.</summary>
    /// <param name="found">The recipe.</param>
    internal RecipeView(Recipe found)
        : this(
            found,
            found.InTank.Ratios(),
            found.InTank.IonBalance(),
            found.InTank.EstimateConductivity(BicarbonateIn(found)),
            null,
            CalculatorModel.DefaultScaleGrams)
    {
    }

    // Water is neutral, so what its cations have over its anions is bicarbonate, and an acid adds an anion for each one it
    // takes away. That is how WaterProfileExtensions.EstimatedAlkalinity reads an analysis; here the water is whatever
    // is in the tank and not from the salts.
    private static double BicarbonateIn(Recipe found) =>
        Math.Max(0, Supplied(found).IonBalance().AcidEquivalents - found.InTank.IonBalance().AcidEquivalents);

    private static Ppm Supplied(Recipe found) => NpkTools.CreatePpmCalculator().CalculatePpm(found.Mix, found.Mix.WaterLiters);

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

    /// <summary>
    /// What was in the water before the salts, in ppm, with what an acid brought. Empty for pure water.
    /// </summary>
    public IEnumerable<(string Element, double Ppm)> InWater
    {
        get
        {
            Ppm supplied = Supplied(Found);
            return Found.Elements
                .Select(element => (element.Element, element.Actual - ValueOf(supplied, element.Element)))
                .Where(rest => rest.Item2 > RoundingError);
        }
    }

    // What is left of a sum in floating point once its parts are taken away again, and then some.
    private const double RoundingError = 1e-6;

    private static double ValueOf(Ppm ppm, string symbol) => symbol switch
    {
        "N" => ppm.Nitrogen.Value,
        "P" => ppm.Phosphorus.Value,
        "K" => ppm.Potassium.Value,
        "Ca" => ppm.Calcium.Value,
        "Mg" => ppm.Magnesium.Value,
        "S" => ppm.Sulfur.Value,
        "Fe" => ppm.Iron.Value,
        "Cu" => ppm.Copper.Value,
        "Mn" => ppm.Manganese.Value,
        "Zn" => ppm.Zinc.Value,
        "B" => ppm.Boron.Value,
        "Mo" => ppm.Molybdenum.Value,
        "Cl" => ppm.Chlorine.Value,
        "Si" => ppm.Silicon.Value,
        "Se" => ppm.Selenium.Value,
        "Na" => ppm.Sodium.Value,
        _ => 0,
    };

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
