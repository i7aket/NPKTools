namespace SYT.NPKTools.Nutrients;

/// <summary>
/// A ready-made target, for somebody who has no figures of their own yet.
/// </summary>
/// <remarks>
/// <para>
/// None of them names sulfur. Five of the figures and ordinary salts already decide the sixth: with the ammonium in a bag
/// of calcium nitrate, the sulfur of the original could only be met by missing the others. It comes along with the
/// potassium and the magnesium, above the published figure.
/// </para>
/// <para>
/// All of them name the six micronutrients, because a recipe without iron starves a crop however exact it is. Where the
/// original does not give a steady figure, it is the highest of the three crops in table 6 of the Eurofins <i>Manual
/// Nutrient Solutions</i>: 1.4 ppm of iron, 0.55 of manganese, 0.33 of zinc, 0.33 of boron, 0.05 of copper and 0.05 of
/// molybdenum. Using it with these targets is a guideline of this library.
/// </para>
/// </remarks>
public sealed record TargetPreset
{
    private const string EurofinsManual =
        "https://cdnmedia.eurofins.com/european-west/media/953249/160825_manual_nutrient_solutions_digital_en.pdf";

    private TargetPreset(string id, string label, string elements, string? source)
    {
        Id = id;
        Label = label;
        Elements = elements;
        Source = source;
    }

    /// <summary>Gets the stable identifier.</summary>
    public string Id { get; }

    /// <summary>Gets the name to show.</summary>
    public string Label { get; }

    /// <summary>
    /// Gets the target in ppm, as <see cref="IPpmTargetParser"/> reads it and without a volume: add <c>L=100</c> for
    /// 100 litres.
    /// </summary>
    public string Elements { get; }

    /// <summary>
    /// Gets the address of the publication N, P, K, Ca and Mg were read in, or null for a guideline: figures without a
    /// source we have read.
    /// </summary>
    public string? Source { get; }

    /// <summary>
    /// A middle-of-the-road mix, and what the calculator opens with. A guideline of this library, not a published formula.
    /// </summary>
    public static TargetPreset Starter { get; } = new(
        "Starter",
        "General purpose",
        "N=150 P=50 K=210 Ca=160 Mg=50 Fe=1.4 Mn=0.55 Zn=0.33 B=0.33 Cu=0.05 Mo=0.05",
        source: null);

    /// <summary>
    /// Solution 1 of Hoagland and Arnon, <i>The Water-Culture Method for Growing Plants without Soil</i>, 1950, page 31.
    /// </summary>
    /// <remarks>
    /// Per litre 1 mmol KH₂PO₄, 5 mmol KNO₃, 5 mmol Ca(NO₃)₂ and 2 mmol MgSO₄, so 64 ppm of sulfur, and the page itself
    /// gives B, Mn, Zn, Cu and Mo in ppm. Iron is ours: there it is added about twice a week instead of kept at a level.
    /// </remarks>
    public static TargetPreset Hoagland { get; } = new(
        "Hoagland",
        "Hoagland and Arnon, solution 1",
        "N=210 P=31 K=235 Ca=200 Mg=49 Fe=1.4 Mn=0.5 Zn=0.05 B=0.5 Cu=0.02 Mo=0.01",
        "https://archive.org/details/watercultureme3450hoag");

    /// <summary>
    /// The figures usually quoted for Steiner's universal solution. A guideline: we have not read his paper.
    /// </summary>
    /// <remarks>
    /// With the 112 ppm of sulfur quoted beside them they come to about 20 meq/L of cations and as much of anions, so
    /// they are at least consistent.
    /// </remarks>
    public static TargetPreset Steiner { get; } = new(
        "Steiner",
        "Steiner, universal",
        "N=168 P=31 K=273 Ca=180 Mg=48 Fe=1.4 Mn=0.55 Zn=0.33 B=0.33 Cu=0.05 Mo=0.05",
        source: null);

    /// <summary>
    /// The nutrient solution for tomato on an inert substrate in the Eurofins <i>Manual Nutrient Solutions</i>, page 56.
    /// </summary>
    /// <remarks>
    /// What is fed, at an EC of 2.6 mS/cm there, not what is found around the roots. The page also has 141 ppm of sulfur
    /// and 35 of chloride, which is left out: no ordinary salt but a chloride brings it.
    /// </remarks>
    public static TargetPreset Tomato { get; } = new(
        "Tomato",
        "Tomato on rock wool",
        "N=227 P=47 K=371 Ca=216 Mg=58 Fe=0.84 Mn=0.55 Zn=0.33 B=0.32 Cu=0.05 Mo=0.05",
        EurofinsManual);

    /// <summary>Gets every preset, the one to start with first.</summary>
    public static IReadOnlyList<TargetPreset> All { get; } = [Starter, Hoagland, Steiner, Tomato];
}
