namespace SYT.NPKTools.Concentrates;

/// <summary>
/// How much of each salt will dissolve in a litre of water, in grams, at 20 °C.
/// </summary>
/// <remarks>
/// <para>
/// A concentrate is the one place in this library where a recipe can be arithmetically perfect and
/// physically impossible. <see cref="ConcentrateComponent.GramsPerLiter"/> says how strong a salt ends up
/// in its tank; this says how strong it can get. Without the second number the first is just a figure to
/// look at.
/// </para>
/// <para>
/// <b>These are screening values, not guarantees.</b> Three things make them approximate. Solubility rises
/// steeply with temperature, and 20 °C is a cool garage rather than a warm one. In a mixture the practical
/// limit for each salt is <em>lower</em> than in pure water, because salts sharing an ion crowd each other
/// out — two potassium salts in one tank will bind sooner than either alone. And a hydrate's figure
/// depends on which hydrate was weighed. So exceeding a limit here means the tank will probably not
/// dissolve; staying under it means only that this particular obstacle is clear.
/// </para>
/// <para>
/// <b>Salts deliberately absent.</b> Calcium chloride hexahydrate, urea phosphate, manganese sulfate
/// monohydrate, the nitrate micro salts, the chelates, sodium silicate and sodium selenate carry no
/// entry, because the figures in circulation for them disagree by more than the check would be worth — a
/// chelate's solubility depends on the formulation, and a deliquescent hydrate's on which hydrate it
/// actually is. Guessing would be worse than declining: a wrong limit either blocks a tank that would have
/// mixed or passes one that will not. A salt with no entry is reported in
/// <see cref="ConcentratePlan.UnknownSolubility"/> rather than assumed to be fine, which is the whole
/// reason <see cref="Limit"/> returns null instead of a default.
/// </para>
/// </remarks>
public sealed class SolubilityTable
{
    private readonly Dictionary<string, double> _gramsPerLitre;

    /// <summary>
    /// Initializes a new instance of the <see cref="SolubilityTable"/> class.
    /// </summary>
    /// <param name="gramsPerLiterAt20C">
    /// Solubility in grams per litre of water at 20 °C, keyed by fertilizer name. Names are matched
    /// case-insensitively. Use <see cref="double.PositiveInfinity"/> for a salt that is miscible.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="gramsPerLiterAt20C"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when any value is zero, negative or NaN.</exception>
    public SolubilityTable(IEnumerable<KeyValuePair<string, double>> gramsPerLiterAt20C)
    {
        ArgumentNullException.ThrowIfNull(gramsPerLiterAt20C);

        _gramsPerLitre = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        foreach ((string name, double limit) in gramsPerLiterAt20C)
        {
            if (double.IsNaN(limit) || limit <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(gramsPerLiterAt20C),
                    limit,
                    $"'{name}' has a solubility of {limit}, which is not a quantity that can dissolve.");
            }

            _gramsPerLitre[name] = limit;
        }
    }

    /// <summary>
    /// Gets the built-in table, covering the salts in the preset catalogue whose published figures agree.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The basis, which is the part that goes wrong.</b> With the exceptions below, a figure is
    /// grams of the salt <em>as the catalogue names it</em> — including its water of crystallisation — per litre of water at 20 °C. It is
    /// ten times the handbook "g per 100 mL" entry for that named hydrate, and the trailing comment on each
    /// line is that entry, so any value can be checked against a reference without unit arithmetic.
    /// </para>
    /// <para>
    /// Getting the basis wrong is the standard way this table becomes dangerous, because handbooks report
    /// hydrates two ways: as the hydrate, or as the anhydrous salt it contains. Magnesium sulfate is 71 g of
    /// the heptahydrate per 100 mL but only 35 g of anhydrous MgSO₄ — a factor of two, and the same figure
    /// appears in circulation under both labels. Ferrous sulfate stood here at 256, which is the anhydrous
    /// salt; the heptahydrate is 468.
    /// </para>
    /// <para>
    /// <b>Three entries are per litre of saturated solution instead</b>: magnesium nitrate, ferrous sulfate
    /// and zinc sulfate. They are worked from the mass percentage and specific gravity in A. Seidell,
    /// <em>Solubilities of Inorganic and Organic Compounds</em>, 2nd ed., 1919
    /// (https://archive.org/details/solubilinorganic00seidrich). A tank is measured by the volume it holds,
    /// so this is the figure to compare it with, and for a very soluble salt the difference is large: a
    /// litre of water takes up some 2.7 kg of magnesium nitrate hexahydrate, but becomes far more than a
    /// litre doing it, and a litre of the result holds 1.01 kg. The other entries keep the handbook basis,
    /// which is too generous in the same way for the most soluble of them — ammonium nitrate, dipotassium
    /// phosphate, urea. Leave headroom there.
    /// </para>
    /// <para>
    /// The greenhouse calcium nitrate is the manufacturer's figure
    /// (https://www.yara.co.uk/crop-nutrition/fertiliser/yaratera/yaratera-calcinit/), which does not say
    /// whether the litre is of water or of solution.
    /// </para>
    /// <para>
    /// The two worth knowing by heart are the low ones, because they are what a concentrate actually runs
    /// into: monocalcium phosphate at 18 g/L and boric acid at 49 g/L bind long before potassium nitrate's
    /// 316 does.
    /// </para>
    /// </remarks>
    public static SolubilityTable Default { get; } = new(new Dictionary<string, double>
    {
        // Macro salts.
        ["Calcium Nitrate, Pure Tetrahydrate (11.9% N, 17% Ca)"] = 1290,   // 129 g/100 mL
        ["Calcium Nitrate Tetrahydrate"] = 1290,     // the same salt under its plain name, for a shelf of your own
        ["Calcium Nitrate, Greenhouse Grade (15.5% N, 19% Ca)"] = 1200,    // Yara, "1200 g/l water solubility at 20 deg C"
        ["Potassium Nitrate"] = 316,                 // 31.6
        ["Magnesium Sulfate Heptahydrate (MGS)"] = 710,   // 71
        ["Magnesium Nitrate Hexahydrate (MAG)"] = 1010,   // 42.33% anhydrous, sp. gr. 1.384, 18 °C
        ["Potassium Dihydrogen Phosphate (MKP)"] = 226,   // 22.6
        ["Potassium Dibasic Phosphate"] = 1490,      // 149.25
        ["Monoammonium Phosphate"] = 383,            // 38.3
        ["Calcium Monobasic Phosphate"] = 18,        // 1.8% — the lowest in the table
        ["Potassium Sulfate (SOP)"] = 111,           // 11.1
        ["Ammonium Sulfate"] = 754,                  // 75.4
        ["Ammonium Nitrate"] = 1920,                 // 192
        ["Ammonium Chloride"] = 372,                 // 37.2
        ["Potassium Chloride"] = 344,                // 34.4
        ["Urea"] = 1080,                             // 108
        ["Phosphoric Acid"] = double.PositiveInfinity,    // miscible, at any strength
        ["Phosphoric Acid 100%"] = double.PositiveInfinity,
        ["Phosphoric Acid 75%"] = double.PositiveInfinity,
        ["Phosphoric Acid 85%"] = double.PositiveInfinity,

        // Micro salts. Boric acid and borax matter most: they are barely soluble and boron is dosed high
        // enough for the limit to bind at concentrate strength.
        ["Boric Acid"] = 49,                         // 4.95
        ["Sodium Borate Decahydrate"] = 51,          // 5.1
        ["Iron(II) Sulfate Heptahydrate"] = 468,     // 26.56 g anhydrous/100 g water at 20 °C, sp. gr. 1.219
        ["Copper Sulfate Pentahydrate"] = 320,       // 32
        ["Zinc Sulfate Monohydrate"] = 545,          // 33.81% anhydrous, sp. gr. 1.452, 15 °C
        ["Sodium Molybdate Dihydrate"] = 840,        // 84
    });

    /// <summary>
    /// Gets an empty table, for a caller who would rather supply every figure themselves.
    /// </summary>
    public static SolubilityTable Empty { get; } = new(new Dictionary<string, double>());

    /// <summary>
    /// Gets the number of salts the table knows about.
    /// </summary>
    public int Count => _gramsPerLitre.Count;

    /// <summary>
    /// Returns a copy of this table with one salt's limit added or replaced.
    /// </summary>
    /// <param name="fertilizerName">The fertilizer's name, matched case-insensitively.</param>
    /// <param name="gramsPerLiterAt20C">
    /// How much dissolves in a litre of water at 20 °C. A bag label or supplier datasheet is the right
    /// source for a salt of your own.
    /// </param>
    /// <returns>A new table; this one is unchanged.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="fertilizerName"/> is null or blank.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="gramsPerLiterAt20C"/> is zero, negative or NaN.
    /// </exception>
    public SolubilityTable With(string fertilizerName, double gramsPerLiterAt20C)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fertilizerName);

        Dictionary<string, double> merged = new(_gramsPerLitre, StringComparer.OrdinalIgnoreCase)
        {
            [fertilizerName] = gramsPerLiterAt20C
        };

        return new SolubilityTable(merged);
    }

    /// <summary>
    /// Gets a salt's solubility, or null when the table has no figure for it.
    /// </summary>
    /// <param name="fertilizerName">The fertilizer's name, matched case-insensitively.</param>
    /// <returns>Grams per litre at 20 °C, or null when unknown.</returns>
    /// <remarks>
    /// Null rather than a default, so that "we do not know" cannot be mistaken for "this is fine". A custom
    /// salt gets null unless its author supplies a figure through <see cref="With"/>.
    /// </remarks>
    public double? Limit(string fertilizerName) =>
        fertilizerName is not null && _gramsPerLitre.TryGetValue(fertilizerName, out double limit)
            ? limit
            : null;
}
