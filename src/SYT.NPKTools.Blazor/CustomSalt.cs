using System.Text.Json.Serialization;
using SYT.NPKTools.Catalog;
using SYT.NPKTools.Fertilizers;

namespace SYT.NPKTools.Blazor;

/// <summary>
/// A fertilizer of somebody's own as links and files described it before <see cref="FertilizerDefinition"/>. It is read
/// and never written.
/// </summary>
internal sealed class CustomSalt
{
    private static readonly Dictionary<string, (string Nutrient, string? Chelate)> Forms = new(StringComparer.Ordinal)
    {
        ["No3"] = ("N-NO3", null),
        ["Nh4"] = ("N-NH4", null),
        ["Nh2"] = ("N-urea", null),
        ["CaEdta"] = ("Ca", "EDTA"),
        ["MgEdta"] = ("Mg", "EDTA"),
        ["FeEdta"] = ("Fe", "EDTA"),
        ["FeDtpa"] = ("Fe", "DTPA"),
        ["FeEddha"] = ("Fe", "EDDHA"),
        ["FeHbed"] = ("Fe", "HBED"),
        ["CuEdta"] = ("Cu", "EDTA"),
        ["MnEdta"] = ("Mn", "EDTA"),
        ["ZnEdta"] = ("Zn", "EDTA"),
    };

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("formula")]
    public string? Formula { get; set; }

    [JsonPropertyName("tank")]
    public ConcentrateType Tank { get; set; } = ConcentrateType.A;

    /// <summary>In elements and never in oxides, keyed by form.</summary>
    [JsonPropertyName("percentages")]
    public Dictionary<string, double>? Percentages { get; set; } = [];

    [JsonPropertyName("solubility")]
    public double? SolubilityGramsPerLitre { get; set; }

    /// <summary>
    /// The same fertilizer as a label, or null when it could never be used.
    /// </summary>
    /// <remarks>
    /// The formula won when both were there, and does here: its percentages become the label, unrounded, so that a recipe
    /// weighs what it did.
    /// </remarks>
    public FertilizerDefinition? ToDefinition()
    {
        List<LabelLine> label;
        if (string.IsNullOrWhiteSpace(Formula))
        {
            label =
            [
                // In one order, or a link and a file that had them in two would come out as two fertilizers.
                .. (Percentages ?? []).Where(form => form.Value > 0).OrderBy(form => form.Key, StringComparer.Ordinal).Select(form =>
                {
                    (string nutrient, string? chelate) = Forms.GetValueOrDefault(form.Key, (form.Key, null));
                    return new LabelLine(nutrient, LabelBasis.Element, form.Value, chelate);
                }),
            ];
        }
        else if (ChemicalFormula.TryParse(Formula, out ChemicalFormula? formula, out _))
        {
            label = OwnFertilizers.LabelOf(formula!);
        }
        else
        {
            return null;
        }

        FertilizerDefinition own = new()
        {
            Id = string.Empty,
            Name = Name?.Trim() ?? string.Empty,
            Label = label,
            Formula = string.IsNullOrWhiteSpace(Formula) ? null : Formula.Trim(),
            Tank = Enum.IsDefined(Tank) ? Tank : null,
            SolubilityGPerL = SolubilityGramsPerLitre is > 0 and < double.PositiveInfinity ? SolubilityGramsPerLitre : null,
        };
        own = own with { Id = OwnFertilizers.IdFor(own) };
        return own.Check().Any(problem => problem.IsError) ? null : own;
    }
}
