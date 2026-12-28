using SYT.NPKTools.Fertilizers;

namespace SYT.NPKTools.Blazor;

/// <summary>
/// A litre of stock solution, for the salts a recipe needs too little of to weigh out each time.
/// </summary>
/// <param name="Salts">The salts in the bottle, with their weights for the reservoir.</param>
/// <param name="ReservoirLitres">The reservoir those weights are for.</param>
/// <remarks>
/// <para>
/// A litre dosed at 1 mL per litre is the classic recipe: Hoagland and Arnon, <em>The Water-Culture Method for Growing
/// Plants without Soil</em>, 1950, page 31, dissolve boric acid, manganese chloride, zinc sulfate, copper sulfate and
/// molybdic acid together in 1 litre and "add 1 cc of this solution for each liter of nutrient solution"
/// (https://archive.org/details/watercultureme3450hoag). Iron is a second solution there, and stays one here.
/// The Eurofins <em>Manual Nutrient Solutions</em> warns that unchelated manganese, zinc and copper narrow the pH range
/// over which an iron chelate is stable.
/// </para>
/// <para>
/// So only the salts of that recipe share a bottle, with two substitutions of our own that no source was found for:
/// manganese as sulfate, which the zinc and copper bring anyway, and molybdenum as the sodium salt. Anything
/// else, borax and silicate included, which are alkaline, gets a bottle to itself, where there is nothing to react with.
/// </para>
/// </remarks>
public sealed record StockBottle(IReadOnlyList<Fertilizer> Salts, double ReservoirLitres)
{
    /// <summary>How many litres of nutrient solution one litre of stock makes.</summary>
    public const double LitresServed = 1000;

    /// <summary>
    /// How many steps of the scales a portion has to be to be weighed: reading to the nearest step is then at most 5 %
    /// off. A guideline: the arithmetic is exact, the 5 % is our choice.
    /// </summary>
    private const double StepsToWeigh = 10;

    /// <summary>
    /// The most of one salt, in grams, a litre of stock is asked to hold. A guideline without a source: chelate
    /// makers do not agree on what dissolves.
    /// </summary>
    private const double MostGramsPerLitre = 50;

    private static readonly string[] Shared =
        ["boric-acid", "manganese-sulfate", "zinc-sulfate", "copper-sulfate", "sodium-molybdate"];

    /// <summary>How much of the bottle goes into the reservoir, in mL.</summary>
    public double Millilitres => ReservoirLitres * 1000 / LitresServed;

    /// <summary>What to weigh for the bottle, in grams.</summary>
    /// <param name="salt">One of <see cref="Salts"/>.</param>
    public double Grams(Fertilizer salt)
    {
        ArgumentNullException.ThrowIfNull(salt);

        return salt.Weight.Value / ReservoirLitres * LitresServed;
    }

    /// <summary>
    /// The step the scales have to show to weigh the least of these out, in grams: the finest there is, if none will do.
    /// </summary>
    public double ScaleNeeded
    {
        get
        {
            double least = Salts.Min(Grams);
            return CalculatorModel.ScaleSteps.FirstOrDefault(step => !IsTooLittle(least, step), CalculatorModel.ScaleSteps[^1]);
        }
    }

    internal static bool IsTooLittle(double grams, double scaleGrams) => grams < StepsToWeigh * scaleGrams;

    /// <summary>
    /// Works out the bottles for a mix: one for the salts that may share, and one for each of the others.
    /// </summary>
    /// <remarks>
    /// None from <see cref="LitresServed"/> up: the dose would be the whole bottle or more than it holds, and the portion
    /// for the bottle no larger than the one for the reservoir. What cannot be weighed is then only warned about.
    /// </remarks>
    internal static IReadOnlyList<StockBottle> For(Solution mix, double scaleGrams) => mix.WaterLiters >= LitresServed ? [] :
    [
        .. mix
            .Where(salt => IsTooLittle(salt.Weight.Value, scaleGrams)
                           && salt.Weight.Value / mix.WaterLiters * LitresServed <= MostGramsPerLitre)
            .GroupBy(salt => Shared.Contains(salt.CatalogueId) ? "shared" : salt.RefId.Value.ToString())
            .Select(bottle => new StockBottle([.. bottle], mix.WaterLiters)),
    ];
}
