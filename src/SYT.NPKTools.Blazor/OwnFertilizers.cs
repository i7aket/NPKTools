using System.Globalization;
using System.Text;
using SYT.NPKTools.Catalog;
using SYT.NPKTools.Fertilizers;

namespace SYT.NPKTools.Blazor;

/// <summary>
/// What there is to do with the fertilizers people describe themselves, apart from keeping them on a shelf.
/// </summary>
internal static class OwnFertilizers
{
    /// <summary>
    /// The id for a fertilizer nobody has given one: worked out from its name and its label.
    /// </summary>
    /// <remarks>
    /// Not random. An old link and the copy this browser remembers are converted apart from each other, and have to come
    /// out as the same fertilizer.
    /// </remarks>
    public static string IdFor(FertilizerDefinition own) => "own-" + Hash($"{own.Name.Trim()}\n{WriteLabel(own.Label)}");

    /// <summary>
    /// A short stand-in for a text: FNV-1a, 64 bit. It only has to tell a few hundred bags apart, and whoever puts one on a
    /// list looks for its twin.
    /// </summary>
    public static string Hash(string text)
    {
        ulong hash = 14695981039346656037;
        foreach (byte part in Encoding.UTF8.GetBytes(text))
        {
            hash = unchecked((hash ^ part) * 1099511628211);
        }

        return hash.ToString("x16", CultureInfo.InvariantCulture);
    }

    /// <summary>The same fertilizer under an id and a name that nothing else has.</summary>
    /// <param name="own">The fertilizer.</param>
    /// <param name="others">Everything it will stand beside.</param>
    public static FertilizerDefinition Free(FertilizerDefinition own, IReadOnlyList<FertilizerDefinition> others)
    {
        string id = own.Id;
        if (others.Any(other => other.Id == id))
        {
            string start = id = IdFor(own);
            for (int number = 2; others.Any(other => other.Id == id); number++)
            {
                id = string.Create(CultureInfo.InvariantCulture, $"{start}-{number}");
            }
        }

        string name = FreeName(own.Name, others.Select(other => other.Name));
        return id == own.Id && name == own.Name ? own : own with { Id = id, Name = name };
    }

    /// <summary>The name itself, or with a number after it when it is taken.</summary>
    public static string FreeName(string name, IEnumerable<string> taken)
    {
        HashSet<string> names = new(taken.Select(other => other.Trim()), StringComparer.OrdinalIgnoreCase);
        string free = name;
        for (int number = 2; names.Contains(free.Trim()); number++)
        {
            free = string.Create(CultureInfo.InvariantCulture, $"{name} ({number})");
        }

        return free;
    }

    /// <summary>
    /// Puts fertilizers from a link, a recipe file or an earlier version beside the grower's own.
    /// </summary>
    /// <param name="mine">The grower's own. None of them changes.</param>
    /// <param name="others">The ones that come along.</param>
    /// <param name="ids">What each of the others is called on the new list, by the id it came with.</param>
    /// <remarks>
    /// One that is there already is not put there twice. One that has the name of another gets a number after it: which of
    /// the two is right is not for a program to say.
    /// </remarks>
    public static List<FertilizerDefinition> Beside(
        IReadOnlyList<FertilizerDefinition> mine,
        IReadOnlyList<FertilizerDefinition> others,
        out Dictionary<string, string> ids)
    {
        List<FertilizerDefinition> all = [.. mine];
        ids = new(StringComparer.Ordinal);
        foreach (FertilizerDefinition other in others)
        {
            // Compared by what a link carries. It leaves the brand and the source at home.
            string entry = WriteEntry(other with { Id = string.Empty });
            FertilizerDefinition? same = all.Find(own => WriteEntry(own with { Id = string.Empty }) == entry);
            if (same is null)
            {
                same = Free(other, all);
                all.Add(same);
            }

            ids.TryAdd(other.Id, same.Id);
        }

        return all;
    }

    /// <summary>Whether two are the same in everything but the id.</summary>
    /// <remarks>A record compares its label as an object, not line by line.</remarks>
    public static bool AreSame(FertilizerDefinition one, FertilizerDefinition other) =>
        one.Label.SequenceEqual(other.Label) && one with { Id = other.Id, Label = other.Label } == other;

    /// <summary>The label of a pure salt, worked out from its formula.</summary>
    public static List<LabelLine> LabelOf(ChemicalFormula formula) =>
    [
        .. LabelLine.Nutrients
            .Select(nutrient => new LabelLine(nutrient, LabelBasis.Element, nutrient switch
            {
                "N-NO3" => formula.NitratePercent,
                "N-NH4" => formula.AmmoniumPercent,
                "N-urea" => formula.AmidePercent,
                _ => formula.PercentOf(nutrient),
            }))
            .Where(line => line.Percent > 0),
    ];

    /// <summary>What is in it, element by element, the forms of nitrogen and the chelates added up.</summary>
    /// <remarks>Lines that make no sense are left out, so that it can be shown while somebody is still typing.</remarks>
    public static IReadOnlyList<(string Symbol, double Percent)> ElementsOf(FertilizerDefinition fertilizer) =>
    [
        .. fertilizer.Label
            .Where(line => line.Percent is > 0 and <= 100)
            .GroupBy(line => line.Nutrient.Split('-')[0])
            .Select(lines => (lines.Key, lines.Sum(line => line.ElementPercent()))),
    ];

    // ---------------------------------------------------------------- in a link

    /// <summary>
    /// One fertilizer as a link carries it: everything that a recipe depends on, and the label as it is printed.
    /// </summary>
    public static string WriteEntry(FertilizerDefinition own) => string.Join(
        '~',
        own.Id,

        // The separator is legal in a name and nowhere else, so that is the only place it is escaped.
        own.Name.Replace("~", "%7E", StringComparison.Ordinal),
        own.Kind == FertilizerKind.Liquid ? "l" : "s",
        Number(own.DensityKgPerL),
        own.Tank?.ToString(),
        WriteLabel(own.Label),
        own.Formula,
        Number(own.SolubilityGPerL));

    /// <summary>Reads what <see cref="WriteEntry"/> wrote, or gives null when it is not whole or cannot be used.</summary>
    public static FertilizerDefinition? ReadEntry(string entry)
    {
        string[] fields = entry.Split('~');
        if (fields.Length != 8)
        {
            return null;
        }

        List<LabelLine> label = [];
        foreach (string line in fields[5].Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] halves = line.Split(':');
            string[] parts = halves[0].Split('.');
            if (halves.Length != 2)
            {
                return null;
            }

            label.Add(new(
                parts[0],
                parts.Contains("o") ? LabelBasis.Oxide : LabelBasis.Element,
                Number(halves[1]) ?? double.NaN,
                parts.Skip(1).FirstOrDefault(part => part != "o")));
        }

        FertilizerDefinition own = new()
        {
            Id = fields[0],
            Name = fields[1].Replace("%7E", "~", StringComparison.Ordinal),
            Kind = fields[2] == "l" ? FertilizerKind.Liquid : FertilizerKind.Solid,
            DensityKgPerL = Number(fields[3]),
            Tank = fields[4] switch { "A" => ConcentrateType.A, "B" => ConcentrateType.B, _ => null },
            Label = label,
            Formula = fields[6].Length == 0 ? null : fields[6],
            SolubilityGPerL = Number(fields[7]),
        };
        return own.Check().Any(problem => problem.IsError) ? null : own;
    }

    // "P.o:52" is 52% P2O5 and "Fe.DTPA:11" is chelated iron.
    private static string WriteLabel(IEnumerable<LabelLine> label) => string.Join(';', label.Select(line =>
        $"{line.Nutrient}{(line.As == LabelBasis.Oxide ? ".o" : null)}{(line.Chelate is null ? null : $".{line.Chelate}")}:{Number(line.Percent)}"));

    private static string? Number(double? value) => value?.ToString("R", CultureInfo.InvariantCulture);

    private static double? Number(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? value : null;
}
