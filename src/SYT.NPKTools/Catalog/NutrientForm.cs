using SYT.NPKTools.Fertilizers;

namespace SYT.NPKTools.Catalog;

/// <summary>
/// Where a line of a label goes in a <see cref="Fertilizer"/>, and where it is read back from.
/// </summary>
internal sealed record NutrientForm(
    string Nutrient,
    string? Chelate,
    Func<Fertilizer, double> Read,
    Func<FertilizerBuilder, double, FertilizerBuilder> Write)
{
    public static IReadOnlyList<NutrientForm> All { get; } =
    [
        new("N-NO3", null, f => f.Nitrogen.Nitrate, (b, percent) => b.AddNo3(percent)),
        new("N-NH4", null, f => f.Nitrogen.Ammonium, (b, percent) => b.AddNh4(percent)),
        new("N-urea", null, f => f.Nitrogen.Amide, (b, percent) => b.AddNh2(percent)),
        new("P", null, f => f.Phosphorus.Value, (b, percent) => b.AddP(percent)),
        new("K", null, f => f.Potassium.Value, (b, percent) => b.AddK(percent)),
        new("Ca", null, f => f.Calcium.CaNonChelated, (b, percent) => b.AddCaNonChelated(percent)),
        new("Ca", "EDTA", f => f.Calcium.CaEdta, (b, percent) => b.AddCaEdta(percent)),
        new("Mg", null, f => f.Magnesium.MgNonChelated, (b, percent) => b.AddMgNonChelated(percent)),
        new("Mg", "EDTA", f => f.Magnesium.MgEdta, (b, percent) => b.AddMgEdta(percent)),
        new("S", null, f => f.Sulfur.Value, (b, percent) => b.AddS(percent)),
        new("Fe", null, f => f.Iron.FeNonChelated, (b, percent) => b.AddFeNonChelated(percent)),
        new("Fe", "EDTA", f => f.Iron.FeEdta, (b, percent) => b.AddFeEdta(percent)),
        new("Fe", "DTPA", f => f.Iron.FeDtpa, (b, percent) => b.AddFeDtpa(percent)),
        new("Fe", "EDDHA", f => f.Iron.FeEddha, (b, percent) => b.AddFeEddha(percent)),
        new("Fe", "HBED", f => f.Iron.FeHbed, (b, percent) => b.AddFeHbed(percent)),
        new("Mn", null, f => f.Manganese.MnNonChelated, (b, percent) => b.AddMnNonChelated(percent)),
        new("Mn", "EDTA", f => f.Manganese.MnEdta, (b, percent) => b.AddMnEdta(percent)),
        new("Zn", null, f => f.Zinc.ZnNonChelated, (b, percent) => b.AddZnNonChelated(percent)),
        new("Zn", "EDTA", f => f.Zinc.ZnEdta, (b, percent) => b.AddZnEdta(percent)),
        new("Cu", null, f => f.Copper.CuNonChelated, (b, percent) => b.AddCuNonChelated(percent)),
        new("Cu", "EDTA", f => f.Copper.CuEdta, (b, percent) => b.AddCuEdta(percent)),
        new("B", null, f => f.Boron.Value, (b, percent) => b.AddB(percent)),
        new("Mo", null, f => f.Molybdenum.Value, (b, percent) => b.AddMo(percent)),
        new("Si", null, f => f.Silicon.Value, (b, percent) => b.AddSi(percent)),
        new("Se", null, f => f.Selenium.Value, (b, percent) => b.AddSe(percent)),
        new("Cl", null, f => f.Chlorine.Value, (b, percent) => b.AddCl(percent)),
        new("Na", null, f => f.Sodium.Value, (b, percent) => b.AddNa(percent)),
    ];

    /// <summary>
    /// The form a line belongs to, or null when there is no such nutrient or it cannot be chelated.
    /// </summary>
    /// <remarks>
    /// The library tells the agents of iron apart. For the other metals it only knows chelated from not chelated, so there
    /// any agent counts as the one it has.
    /// </remarks>
    public static NutrientForm? Of(string nutrient, string? chelate) =>
        All.FirstOrDefault(form => form.Nutrient == nutrient && form.Chelate == chelate)
        ?? (chelate is not null && LabelLine.Chelates.Contains(chelate)
            ? All.FirstOrDefault(form => form.Nutrient == nutrient && form.Chelate is not null)
            : null);
}
