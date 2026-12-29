using System.Text;
using System.Text.Json;
using SYT.NPKTools.Concentrates;
using SYT.NPKTools.Fertilizers;
using SYT.NPKTools.Nutrients;

namespace SYT.NPKTools.Catalog;

/// <summary>
/// Lists of fertilizers: the built-in one, and the file people keep and exchange their own in.
/// </summary>
/// <remarks>The file is described in <c>docs/fertilizer-format.md</c>.</remarks>
public static class FertilizerCatalog
{
    /// <summary>The largest file, in bytes of UTF-8. A guideline, against a file picked by mistake.</summary>
    public const int MaxBytes = 200 * 1024;

    /// <summary>The most fertilizers on a list. A guideline as well.</summary>
    public const int MaxItems = 200;

    internal const string Schema = "npktools-fertilizers";

    internal const int Version = 1;

    /// <summary>
    /// Gets the 39 salts of <see cref="FertilizerCollectionBuilder.All"/> as definitions, to put on a list with your own.
    /// </summary>
    /// <remarks>
    /// An array underneath, as the list you put together should be if a static page hands it to an interactive component:
    /// Blazor sends it as JSON and reads it back by its own type, which <c>[.. a, .. b]</c> as an interface does not have.
    /// </remarks>
    public static IReadOnlyList<FertilizerDefinition> BuiltIn { get; } =
        new FertilizerCollectionBuilder().All().Build().Select(Describe).ToArray();

    /// <summary>
    /// Checks every fertilizer of a list, by itself and against the others.
    /// </summary>
    /// <param name="fertilizers">The list.</param>
    /// <returns>The problems in the order of the list, each with its <see cref="FertilizerProblem.Item"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="fertilizers"/> or one of them is null.</exception>
    public static IReadOnlyList<FertilizerProblem> Check(IReadOnlyList<FertilizerDefinition> fertilizers)
    {
        ArgumentNullException.ThrowIfNull(fertilizers);

        if (fertilizers.Count > MaxItems)
        {
            return [new(FertilizerProblemKind.TooManyItems, $"There are {fertilizers.Count} fertilizers, and {MaxItems} is the most.")];
        }

        FertilizerCheck[] all = [.. fertilizers.Select(fertilizer => new FertilizerCheck(fertilizer))];
        return
        [
            .. all.SelectMany((one, index) => one
                .Against([.. all.Where((_, other) => other != index)])
                .Select(problem => problem with { Item = index })),
        ];
    }

    /// <summary>
    /// Reads a file and checks all of it, so that somebody can be shown what is in it before anything is taken over.
    /// </summary>
    /// <param name="json">The contents of the file.</param>
    /// <returns>What is in the file and everything found wrong with it. Nothing a file may hold makes it throw.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="json"/> is null.</exception>
    public static FertilizerFile Read(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        if (Encoding.UTF8.GetByteCount(json) > MaxBytes)
        {
            return Refuse(FertilizerProblemKind.FileTooLarge, $"The file is larger than {MaxBytes / 1024} KB.");
        }

        FertilizerFileContent content;
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;

            // Before the rest is looked at: a later version may have fields that are a mistake in this one.
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("schema", out JsonElement schema)
                || schema.ValueKind != JsonValueKind.String
                || !schema.ValueEquals(Schema))
            {
                return Refuse(FertilizerProblemKind.FileOfAnotherKind, $"The file does not say \"schema\": \"{Schema}\".");
            }

            if (root.TryGetProperty("version", out JsonElement version)
                && version.ValueKind == JsonValueKind.Number
                && version.TryGetInt32(out int number)
                && number > Version)
            {
                return Refuse(FertilizerProblemKind.FileTooNew, $"The file has version {number}, and this library reads version {Version}.");
            }

            content = JsonSerializer.Deserialize(json, FertilizerJson.Content)!;
            if (content.Version != Version)
            {
                return Refuse(FertilizerProblemKind.FileUnreadable, $"There is no version {content.Version}.", "$.version");
            }

            // The serializer checks a property for null, and not what is in a list.
            if (content.Items.Any(item => item is null || item.Label.Any(line => line is null)))
            {
                return Refuse(FertilizerProblemKind.FileUnreadable, "A fertilizer or a line of a label is null.", "$.items");
            }
        }
        catch (Exception e) when (e is JsonException or ArgumentException or InvalidOperationException)
        {
            // The last two are how the reader refuses half of a surrogate pair, as itself and as an escape.
            return Refuse(FertilizerProblemKind.FileUnreadable, e.Message, (e as JsonException)?.Path);
        }

        return new(content.Items, Check(content.Items));
    }

    /// <summary>
    /// Writes a file that <see cref="Read"/> takes. The same list always gives the same text.
    /// </summary>
    /// <param name="fertilizers">The list.</param>
    /// <returns>Indented JSON, with <c>\n</c> between the lines on every system.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="fertilizers"/> or one of them is null.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <see cref="Check"/> finds an error, or the file would be over <see cref="MaxBytes"/>.
    /// </exception>
    public static string Write(IReadOnlyList<FertilizerDefinition> fertilizers)
    {
        ThrowIfUnusable(fertilizers);

        string json = JsonSerializer.Serialize(new FertilizerFileContent(Schema, Version, fertilizers), FertilizerJson.Content);
        return Encoding.UTF8.GetByteCount(json) <= MaxBytes
            ? json
            : throw new ArgumentException($"The file would be larger than {MaxBytes / 1024} KB.", nameof(fertilizers));
    }

    /// <summary>
    /// Turns a list into what <see cref="Recipes.RecipeRequest.Fertilizers"/> takes.
    /// </summary>
    /// <param name="fertilizers">The list.</param>
    /// <returns>The fertilizers in the same order.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="fertilizers"/> or one of them is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <see cref="Check"/> finds an error.</exception>
    public static IReadOnlyList<Fertilizer> ToFertilizers(IReadOnlyList<FertilizerDefinition> fertilizers)
    {
        ThrowIfUnusable(fertilizers);

        return [.. fertilizers.Select(fertilizer => fertilizer.ToFertilizer())];
    }

    private static void ThrowIfUnusable(IReadOnlyList<FertilizerDefinition> fertilizers)
    {
        if (Check(fertilizers).FirstOrDefault(problem => problem.IsError) is { } error)
        {
            string which = error.Item is { } item ? $"'{fertilizers[item].Name}', number {item + 1} on the list: " : string.Empty;
            throw new ArgumentException(which + error.Message, nameof(fertilizers));
        }
    }

    private static FertilizerFile Refuse(FertilizerProblemKind kind, string message, string? value = null) =>
        new([], [new(kind, message, value)]);

    private static FertilizerDefinition Describe(Fertilizer salt)
    {
        double? density = salt.CatalogueId switch
        {
            "phosphoric-acid-75" => Acid.Phosphoric75.DensityGramsPerMillilitre,
            "phosphoric-acid-85" => Acid.Phosphoric85.DensityGramsPerMillilitre,
            _ => null,
        };

        return new()
        {
            Id = salt.CatalogueId!,
            Name = salt.Name.Value,
            Kind = density is null ? FertilizerKind.Solid : FertilizerKind.Liquid,
            DensityKgPerL = density,
            Label =
            [
                .. NutrientForm.All
                    .Where(form => form.Read(salt) > 0)
                    .Select(form => new LabelLine(form.Nutrient, LabelBasis.Element, form.Read(salt), form.Chelate)),
            ],

            // "Fe-DTPA" and "Fe-EDDHA" stand where a formula would, and are none.
            Formula = ChemicalFormula.TryParse(salt.Formula.Value, out _, out _) ? salt.Formula.Value : null,

            // An acid mixes with water in any amount, and a file has no way to say so.
            SolubilityGPerL = SolubilityTable.Default.Limit(salt.Name.Value) is { } limit && double.IsFinite(limit) ? limit : null,
            Tank = salt.Type,
        };
    }
}

/// <summary>
/// What <see cref="FertilizerCatalog.Read"/> found in a file.
/// </summary>
/// <param name="Items">The fertilizers, those with errors included. Empty when the file could not be read at all.</param>
/// <param name="Problems">What is wrong or worth a second look. <see cref="FertilizerProblem.Item"/> says with which one.</param>
public sealed record FertilizerFile(IReadOnlyList<FertilizerDefinition> Items, IReadOnlyList<FertilizerProblem> Problems)
{
    /// <summary>Gets whether there is an error, so that the file cannot be used as it is.</summary>
    public bool HasErrors => Problems.Any(problem => problem.IsError);
}
