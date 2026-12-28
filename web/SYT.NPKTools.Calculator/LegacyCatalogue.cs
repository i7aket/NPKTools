namespace SYT.NPKTools.Calculator;

/// <summary>
/// The catalogue as it stood when links and files identified a built-in salt by its position or its name.
/// </summary>
/// <remarks>
/// <b>Frozen. Never add, remove, reorder or correct a line.</b> A version 1 or 2 link means position 6 of this
/// list, and a file saved then carries the name printed here, whatever the salt is called today. New salts need
/// no entry: everything written since carries <see cref="Fertilizers.Fertilizer.CatalogueId"/>.
/// </remarks>
public static class LegacyCatalogue
{
    /// <summary>Every salt of that catalogue, in the order its positions count.</summary>
    public static IReadOnlyList<(string Name, string Id)> Salts { get; } =
    [
        ("Ammonium Chloride", "ammonium-chloride"),
        ("Ammonium Nitrate", "ammonium-nitrate"),
        ("Ammonium Sulfate", "ammonium-sulfate"),
        ("Boric Acid", "boric-acid"),
        ("Calcium Chloride Hexahydrate (CALC)", "calcium-chloride"),
        ("Calcium Monobasic Phosphate", "monocalcium-phosphate"),
        ("Calcium Nitrate Tetrahydrate", "calcium-nitrate-pure"),
        ("Copper Nitrate Hexahydrate", "copper-nitrate"),
        ("Copper Sulfate Pentahydrate", "copper-sulfate"),
        ("EDTA Cu15%", "copper-edta"),
        ("EDTA Fe13%", "iron-edta"),
        ("EDTA Mn13%", "manganese-edta"),
        ("EDTA Zn15%", "zinc-edta"),
        ("Iron(II) Sulfate Heptahydrate", "iron-sulfate"),
        ("Iron(III) Nitrate Nonahydrate", "iron-nitrate"),
        ("Magnesium Nitrate Hexahydrate (MAG)", "magnesium-nitrate"),
        ("Magnesium Sulfate Heptahydrate (MGS)", "magnesium-sulfate"),
        ("Manganese Nitrate", "manganese-nitrate"),
        ("Manganese Sulfate Monohydrate", "manganese-sulfate"),
        ("Monoammonium Phosphate", "monoammonium-phosphate"),
        ("Phosphoric Acid", "phosphoric-acid-100"),
        ("Potassium Chloride", "potassium-chloride"),
        ("Potassium Dibasic Phosphate", "dipotassium-phosphate"),
        ("Potassium Dihydrogen Phosphate (MKP)", "monopotassium-phosphate"),
        ("Potassium Nitrate", "potassium-nitrate"),
        ("Potassium Sulfate (SOP)", "potassium-sulfate"),
        ("Sodium Borate Decahydrate", "borax"),
        ("Sodium Molybdate Dihydrate", "sodium-molybdate"),
        ("Sodium Selenate", "sodium-selenate"),
        ("Sodium Silicate", "sodium-silicate"),
        ("Urea", "urea"),
        ("Urea Phosphate (UP)", "urea-phosphate"),
        ("Zinc Nitrate Hexahydrate", "zinc-nitrate"),
        ("Zinc Sulfate Monohydrate", "zinc-sulfate"),
    ];

    private static readonly Dictionary<string, string> IdsByName =
        Salts.ToDictionary(salt => salt.Name, salt => salt.Id, StringComparer.Ordinal);

    /// <summary>Reads an old name as the id of the salt it meant, and leaves anything else as it is.</summary>
    /// <param name="nameOrId">An entry of a saved shelf.</param>
    /// <returns>The id, or <paramref name="nameOrId"/> itself.</returns>
    public static string ToId(string nameOrId) => IdsByName.GetValueOrDefault(nameOrId, nameOrId);
}
