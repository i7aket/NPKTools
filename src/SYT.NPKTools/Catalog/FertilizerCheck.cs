using System.Text.RegularExpressions;
using SYT.NPKTools.Fertilizers;
using Kind = SYT.NPKTools.Catalog.FertilizerProblemKind;

namespace SYT.NPKTools.Catalog;

/// <summary>
/// The rules for a <see cref="FertilizerDefinition"/>. An instance holds one of them with its composition worked out, so
/// that checking a list does not work it out again for every pair.
/// </summary>
internal sealed partial class FertilizerCheck
{
    // Guideline: far longer than any id of the catalogue.
    private const int MaxIdLength = 80;

    /// <summary>
    /// The most phosphorus and potassium in a dry salt of the catalogue, rounded up: 26.9% in monoammonium phosphate and
    /// 52.4% in potassium chloride. A guideline: pure phosphoric acid has 31.6% P and potassium hydroxide 69.7% K.
    /// </summary>
    private static readonly (string Nutrient, double Percent)[] MostAsElement = [("P", 27), ("K", 53)];

    /// <summary>How far a label may be from its formula, in percentage points. A guideline without a source.</summary>
    private const double FormulaTolerance = 0.5;

    /// <summary>
    /// The chloride to warn from, in percent. Regulation (EU) 2019/1009, Annex III, Part I, point 9: "poor in chloride"
    /// may only be said of less than 30 g/kg.
    /// </summary>
    private const double MuchChloride = 3;

    /// <summary>
    /// How far apart rounding puts two labels of one product, as a part of the figure. A guideline without a source.
    /// </summary>
    private const double Rounding = 0.01;

    // Worked out from its formula, KCl comes to a hair over 100.
    private const double Whole = 100 + 1e-9;

    private readonly FertilizerDefinition _it;

    public FertilizerCheck(FertilizerDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        _it = definition;
        Elements = definition.Label
            .Where(line => IsPercent(line.Percent) && line.Percent > 0 && HasForm(line) && HasBasis(line))
            .GroupBy(line => (line.Nutrient, line.Chelate))
            .ToDictionary(lines => lines.Key, lines => lines.Sum(line => line.ElementPercent()));
    }

    /// <summary>The composition in elements. A line that makes no sense is left out: it is an error of its own.</summary>
    public IReadOnlyDictionary<(string Nutrient, string? Chelate), double> Elements { get; }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*\\z")]
    private static partial Regex Id();

    private static bool IsPercent(double value) => value is >= 0 and <= 100;

    private static bool IsQuantity(double value) => double.IsFinite(value) && value > 0;

    private static bool HasForm(LabelLine line) => NutrientForm.Of(line.Nutrient, line.Chelate) is not null;

    private static bool HasBasis(LabelLine line) =>
        line.As == LabelBasis.Element || (line.As == LabelBasis.Oxide && LabelLine.OxideOf(line.Nutrient) is not null);

    private double Percent(string nutrient) => Elements.Where(part => part.Key.Nutrient == nutrient).Sum(part => part.Value);

    private bool IsNamedLike(FertilizerCheck other) =>
        string.Equals(_it.Name.Trim(), other._it.Name.Trim(), StringComparison.OrdinalIgnoreCase);

    private bool IsMadeLike(FertilizerCheck other) =>
        Elements.Count == other.Elements.Count &&
        Elements.All(part => other.Elements.TryGetValue(part.Key, out double percent)
                             && Math.Abs(percent - part.Value) <= Rounding * Math.Max(percent, part.Value));

    /// <summary>Applies every rule.</summary>
    /// <param name="others">What else is on the list.</param>
    /// <returns>The errors, then the warnings.</returns>
    public IReadOnlyList<FertilizerProblem> Against(IReadOnlyList<FertilizerCheck> others) => [.. Errors(others), .. Warnings(others)];

    private IEnumerable<FertilizerProblem> Errors(IReadOnlyList<FertilizerCheck> others)
    {
        if (_it.Id.Length > MaxIdLength || !Id().IsMatch(_it.Id))
        {
            yield return new(Kind.IdInvalid, $"The id has to be a-z and 0-9 with single hyphens between them, {MaxIdLength} characters at most.", _it.Id);
        }
        else if (others.Any(other => other._it.Id == _it.Id))
        {
            yield return new(Kind.IdRepeated, $"The id '{_it.Id}' is on the list already.", _it.Id);
        }
        else if (FertilizerCatalog.BuiltIn.FirstOrDefault(salt => salt.Id == _it.Id) is { } salt && !IsMadeLike(new FertilizerCheck(salt)))
        {
            yield return new(Kind.IdOfBuiltIn, $"The id '{_it.Id}' belongs to the built-in '{salt.Name}', which has another composition.", salt.Name);
        }

        if (string.IsNullOrWhiteSpace(_it.Name))
        {
            yield return new(Kind.NameMissing, "There is no name.");
        }
        else if (others.Any(IsNamedLike))
        {
            yield return new(Kind.NameRepeated, $"The name '{_it.Name.Trim()}' is on the list already.", _it.Name.Trim());
        }

        if (!Enum.IsDefined(_it.Kind))
        {
            yield return new(Kind.ValueUnknown, $"There is no kind {_it.Kind}.", nameof(_it.Kind));
        }

        if (_it.Tank is { } tank && !Enum.IsDefined(tank))
        {
            yield return new(Kind.ValueUnknown, $"There is no tank {tank}.", nameof(_it.Tank));
        }

        if (_it.Label.All(line => line.Percent == 0))
        {
            yield return new(Kind.NoNutrients, "There is no nutrient on the label.");
        }

        foreach (LabelLine line in _it.Label)
        {
            if (!LabelLine.Nutrients.Contains(line.Nutrient))
            {
                yield return new(Kind.NutrientUnknown, $"'{line.Nutrient}' is not one of {string.Join(", ", LabelLine.Nutrients)}.", line.Nutrient);
            }
            else if (!HasForm(line))
            {
                yield return new(Kind.ChelateUnknown, $"{line.Nutrient} cannot be declared with the chelating agent '{line.Chelate}'.", line.Nutrient);
            }
            else if (!Enum.IsDefined(line.As))
            {
                yield return new(Kind.ValueUnknown, $"{line.Nutrient} is declared neither as the element nor as an oxide.", nameof(line.As));
            }
            else if (!HasBasis(line))
            {
                yield return new(Kind.NoOxideForm, $"{line.Nutrient} is declared as the element, not as an oxide.", line.Nutrient);
            }

            if (!IsPercent(line.Percent))
            {
                yield return new(Kind.PercentOutOfRange, $"The figure for {line.Nutrient} has to be from 0 to 100 percent.", line.Nutrient);
            }
        }

        foreach (var lines in _it.Label.GroupBy(line => (line.Nutrient, line.Chelate)).Where(lines => lines.Skip(1).Any()))
        {
            yield return new(Kind.NutrientRepeated, $"{lines.Key.Nutrient} is on the label twice.", lines.Key.Nutrient);
        }

        // As elements: an honest label of potassium chloride has 63% K2O beside 47% Cl.
        if (Elements.Values.Sum() > Whole)
        {
            yield return new(Kind.TotalOver100, "The nutrients come to more than 100 percent.");
        }

        if (!string.IsNullOrWhiteSpace(_it.Formula) && !ChemicalFormula.TryParse(_it.Formula, out _, out FormulaProblem? problem))
        {
            yield return new(Kind.FormulaUnreadable, problem!.Message, problem.Value);
        }

        if (_it.DensityKgPerL is { } density && !IsQuantity(density))
        {
            yield return new(Kind.DensityOutOfRange, "The density has to be a number above zero.");
        }

        if (_it.SolubilityGPerL is { } solubility && !IsQuantity(solubility))
        {
            yield return new(Kind.SolubilityOutOfRange, "The solubility has to be a number above zero.");
        }
    }

    private IEnumerable<FertilizerProblem> Warnings(IReadOnlyList<FertilizerCheck> others)
    {
        if (Elements.Count > 0 && others.FirstOrDefault(IsMadeLike) is { } twin)
        {
            string name = twin._it.Name.Trim();
            yield return new(Kind.SameComposition, $"The composition is the same as in '{name}'. A recipe takes one of the two.", name);
        }

        string[] oxides =
        [
            .. MostAsElement
                .Where(most => _it.Label.Any(line =>
                    line.Nutrient == most.Nutrient && line.As == LabelBasis.Element && line.Percent > most.Percent))
                .Select(most => most.Nutrient),
        ];
        if (oxides.Length > 0)
        {
            yield return new(
                Kind.LooksLikeOxide,
                $"No dry salt has this much {string.Join(" and ", oxides)}. "
                    + $"The label probably means {string.Join(" and ", oxides.Select(LabelLine.OxideOf))}.",
                string.Join(", ", oxides));
        }

        // The same Annex III has a label print the total of a micronutrient and the chelated amount. Typed in as two lines
        // they add up to twice the iron.
        string[] totals =
        [
            .. Elements
                .Where(part => part.Key.Chelate is null
                               && Percent(part.Key.Nutrient) - part.Value is var chelated and > 0
                               && part.Value >= chelated)
                .Select(part => part.Key.Nutrient),
        ];
        if (totals.Length > 0)
        {
            yield return new(
                Kind.ChelateInTotal,
                $"{string.Join(", ", totals)}: if the figure without a chelating agent is the total, take the chelated part off it.",
                string.Join(", ", totals));
        }

        if (ChemicalFormula.TryParse(_it.Formula, out ChemicalFormula? formula, out _))
        {
            string[] apart =
            [
                .. LabelLine.Nutrients
                    .Where(nutrient => Math.Abs(Percent(nutrient) - PercentOf(formula!, nutrient)) > FormulaTolerance),
            ];
            if (apart.Length > 0)
            {
                yield return new(
                    Kind.FormulaDisagrees,
                    $"The formula gives another figure for {string.Join(", ", apart)} than the label.",
                    string.Join(", ", apart));
            }
        }

        if (Percent("N-urea") > 0)
        {
            yield return new(Kind.HasUrea, "There is urea in it, which plants in hydroponics take up unreliably.");
        }

        if (Percent("Cl") >= MuchChloride)
        {
            yield return new(Kind.HighChloride, "There is 3 percent of chloride in it or more.");
        }

        if (_it.Kind == FertilizerKind.Liquid && _it.DensityKgPerL is null)
        {
            yield return new(Kind.DensityMissing, "Without the density of a liquid its grams cannot be turned into millilitres.");
        }

        if (_it.SolubilityGPerL is null)
        {
            yield return new(Kind.SolubilityMissing, "Without the solubility a concentrate with it cannot be checked.");
        }
    }

    private static double PercentOf(ChemicalFormula formula, string nutrient) => nutrient switch
    {
        "N-NO3" => formula.NitratePercent,
        "N-NH4" => formula.AmmoniumPercent,
        "N-urea" => formula.AmidePercent,
        _ => formula.PercentOf(nutrient),
    };
}
