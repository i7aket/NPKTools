using System.Globalization;
using System.Text;
using SYT.NPKTools.Internal;
using static SYT.NPKTools.Internal.Labels;

namespace SYT.NPKTools.Fertilizers;

/// <summary>
/// Human-readable renderings of a <see cref="Fertilizer"/>, and what kind of salt it is.
/// All text uses the invariant culture so reports are reproducible across machines.
/// </summary>
public static class FertilizerExtensions
{
    /// <summary>
    /// Renders a multi-line report listing the fertilizer's identity and every non-zero nutrient.
    /// </summary>
    /// <param name="fertilizer">The fertilizer to describe.</param>
    /// <returns>A multi-line report string.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="fertilizer"/> is null.</exception>
    public static string Report(this Fertilizer fertilizer)
    {
        ArgumentNullException.ThrowIfNull(fertilizer);

        StringBuilder stringBuilder = new();
        stringBuilder.AppendLine(CultureInfo.InvariantCulture, $"{Name}: {fertilizer.Name.Value}");
        stringBuilder.AppendLine(CultureInfo.InvariantCulture, $"{Formula}: {fertilizer.Formula.Value}");
        // Qualified because the Labels constant and the ConcentrateType enum now share a namespace.
        stringBuilder.AppendLine(CultureInfo.InvariantCulture, $"{Labels.ConcentrateType}: {fertilizer.Type}");
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Weight, fertilizer.Weight.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Nitrogen, fertilizer.Nitrogen.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, $"{SubItemPrefix}{NitrateNo3}", fertilizer.Nitrogen.Nitrate);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, $"{SubItemPrefix}{AmmoniumNh4}",
            fertilizer.Nitrogen.Ammonium);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, $"{SubItemPrefix}{AmideNh2}", fertilizer.Nitrogen.Amide);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Phosphorus, fertilizer.Phosphorus.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Potassium, fertilizer.Potassium.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Calcium, fertilizer.Calcium.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, $"{SubItemPrefix}{Edta}", fertilizer.Calcium.CaEdta);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Magnesium, fertilizer.Magnesium.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, $"{SubItemPrefix}{Edta}", fertilizer.Magnesium.MgEdta);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Sulfur, fertilizer.Sulfur.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Chlorine, fertilizer.Chlorine.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Iron, fertilizer.Iron.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, $"{SubItemPrefix}{Edta}", fertilizer.Iron.FeEdta);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, $"{SubItemPrefix}{Dtpa}", fertilizer.Iron.FeDtpa);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, $"{SubItemPrefix}{Eddha}", fertilizer.Iron.FeEddha);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, $"{SubItemPrefix}{Hbed}", fertilizer.Iron.FeHbed);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, $"{SubItemPrefix}{OrthoOrtho}", fertilizer.Iron.FeOrthoPart);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Copper, fertilizer.Copper.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, $"{SubItemPrefix}{Edta}", fertilizer.Copper.CuEdta);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Manganese, fertilizer.Manganese.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, $"{SubItemPrefix}{Edta}", fertilizer.Manganese.MnEdta);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Zinc, fertilizer.Zinc.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, $"{SubItemPrefix}{Edta}", fertilizer.Zinc.ZnEdta);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Boron, fertilizer.Boron.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Molybdenum, fertilizer.Molybdenum.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Silicon, fertilizer.Silicon.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Selenium, fertilizer.Selenium.Value);
        ReportFormatter.AppendLineIfNonZero(stringBuilder, Sodium, fertilizer.Sodium.Value);
        return stringBuilder.ToString();
    }

    /// <summary>
    /// Renders a single-line summary of the fertilizer's non-zero nutrients,
    /// for example <c>"N 11.86 | Ca 16.97"</c>.
    /// </summary>
    /// <param name="fertilizer">The fertilizer to summarize.</param>
    /// <returns>A pipe-separated summary, or an empty string when the fertilizer carries no nutrients.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="fertilizer"/> is null.</exception>
    public static string GetNutrientSummary(this Fertilizer fertilizer)
    {
        ArgumentNullException.ThrowIfNull(fertilizer);

        (string Symbol, double Value)[] nutrients =
        [
            (Names.N, fertilizer.Nitrogen.Value),
            (Names.P, fertilizer.Phosphorus.Value),
            (Names.K, fertilizer.Potassium.Value),
            (Names.Ca, fertilizer.Calcium.Value),
            (Names.Mg, fertilizer.Magnesium.Value),
            (Names.S, fertilizer.Sulfur.Value),
            (Names.Fe, fertilizer.Iron.Value),
            (Names.Cu, fertilizer.Copper.Value),
            (Names.Mn, fertilizer.Manganese.Value),
            (Names.Zn, fertilizer.Zinc.Value),
            (Names.B, fertilizer.Boron.Value),
            (Names.Mo, fertilizer.Molybdenum.Value),
            (Names.Cl, fertilizer.Chlorine.Value),
            (Names.Si, fertilizer.Silicon.Value),
            (Names.Se, fertilizer.Selenium.Value),
            (Names.Na, fertilizer.Sodium.Value)
        ];

        return string.Join(" | ", nutrients
            .Where(nutrient => nutrient.Value > 0)
            .Select(nutrient => string.Create(CultureInfo.InvariantCulture, $"{nutrient.Symbol} {nutrient.Value:N2}")));
    }

    /// <summary>
    /// Reports whether a salt belongs to the micro tier.
    /// </summary>
    /// <remarks>
    /// Carrying any micronutrient is what decides it, even when the salt also carries a macro element.
    /// Iron sulfate is a micro salt whose sulfur is incidental: dosing it to meet a sulfur target would
    /// mean iron at a hundred times the intended rate. This mirrors how the built-in catalogue is split.
    /// </remarks>
    /// <param name="fertilizer">The salt to classify.</param>
    /// <returns><see langword="true"/> when the salt carries at least one micronutrient.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="fertilizer"/> is null.</exception>
    public static bool IsMicro(this Fertilizer fertilizer)
    {
        ArgumentNullException.ThrowIfNull(fertilizer);

        return fertilizer.Iron.Value > 0 || fertilizer.Copper.Value > 0 || fertilizer.Manganese.Value > 0
            || fertilizer.Zinc.Value > 0 || fertilizer.Boron.Value > 0 || fertilizer.Molybdenum.Value > 0
            || fertilizer.Silicon.Value > 0 || fertilizer.Selenium.Value > 0;
    }
}
