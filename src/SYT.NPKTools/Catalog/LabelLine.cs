using System.Text.Json.Serialization;
using SYT.NPKTools.Fertilizers;

namespace SYT.NPKTools.Catalog;

/// <summary>
/// Whether a label gives a nutrient as the element or as its oxide.
/// </summary>
public enum LabelBasis
{
    /// <summary>The element itself, as in 22.8% P.</summary>
    Element,

    /// <summary>The oxide, as in 52% P₂O₅. See <see cref="LabelLine.OxideOf"/>.</summary>
    Oxide,
}

/// <summary>
/// One figure of a label, just as it is printed.
/// </summary>
/// <param name="Nutrient">One of <see cref="Nutrients"/>.</param>
/// <param name="As">
/// What the figure is of. There is no default: phosphorus read as the wrong one is out by a factor of 2.3.
/// </param>
/// <param name="Percent">Percent by weight, from 0 to 100.</param>
/// <param name="Chelate">The agent that holds the metal, one of <see cref="Chelates"/>, or null when none does.</param>
public sealed record LabelLine(
    string Nutrient,
    LabelBasis As,
    double Percent,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Chelate = null)
{
    // P, K, Ca, Mg, Na and S are the ones Regulation (EU) 2019/1009, Annex III, Part I, point 10 converts. Silicon is
    // printed as SiO2 by custom.
    private static readonly Dictionary<string, (string Formula, double Share)> Oxides =
        new (string Element, string Formula)[]
        {
            ("P", "P2O5"), ("K", "K2O"), ("Ca", "CaO"), ("Mg", "MgO"), ("S", "SO3"), ("Si", "SiO2"), ("Na", "Na2O"),
        }
        .ToDictionary(oxide => oxide.Element, oxide => (oxide.Formula, ShareOf(oxide.Element, oxide.Formula)), StringComparer.Ordinal);

    /// <summary>
    /// Gets everything a label can declare, in the order to show it: <c>N-NO3</c>, <c>N-NH4</c>, <c>N-urea</c>, then the
    /// other elements by their symbols.
    /// </summary>
    public static IReadOnlyList<string> Nutrients { get; } = [.. NutrientForm.All.Select(form => form.Nutrient).Distinct()];

    /// <summary>
    /// Gets the chelating agents a metal can be declared with: <c>EDTA</c>, <c>DTPA</c>, <c>EDDHA</c> and <c>HBED</c>.
    /// </summary>
    public static IReadOnlyList<string> Chelates { get; } =
        [.. NutrientForm.All.Where(form => form.Nutrient == "Fe").Select(form => form.Chelate).OfType<string>()];

    /// <summary>
    /// The oxide a label gives a nutrient as, <c>P2O5</c> for <c>P</c>.
    /// </summary>
    /// <param name="nutrient">One of <see cref="Nutrients"/>.</param>
    /// <returns>The formula, or null for what is only declared as the element, such as nitrogen and iron.</returns>
    public static string? OxideOf(string nutrient) =>
        Oxides.TryGetValue(nutrient, out (string Formula, double Share) oxide) ? oxide.Formula : null;

    /// <summary>
    /// Works out the figure as the element, which is what everything else in this library counts in.
    /// </summary>
    /// <returns>Percent by weight.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the line says oxide and the nutrient has none, or <see cref="As"/> is neither of the two.
    /// </exception>
    /// <remarks>
    /// By atomic mass, so P₂O₅ × 0.4364. The regulation rounds the same factor to 0.436, and the difference does not
    /// show on a label.
    /// </remarks>
    public double ElementPercent()
    {
        if (As == LabelBasis.Element)
        {
            return Percent;
        }

        return As == LabelBasis.Oxide && Oxides.TryGetValue(Nutrient, out (string Formula, double Share) oxide)
            ? Percent * oxide.Share
            : throw new InvalidOperationException($"'{Nutrient}' is not declared as an oxide.");
    }

    private static double ShareOf(string element, string oxide) =>
        ChemicalFormula.TryParse(oxide, out ChemicalFormula? formula, out FormulaProblem? problem)
            ? formula!.PercentOf(element) / 100
            : throw new InvalidOperationException(problem!.Message);
}
