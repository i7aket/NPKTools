using System.Text.Json;
using System.Text.Json.Serialization;
using SYT.NPKTools.Blazor.Localisation;
using SYT.NPKTools.Recipes;

namespace SYT.NPKTools.Calculator.Embed;

/// <summary>
/// A recipe as the page around the frame gets it.
/// </summary>
/// <remarks>
/// Other people's pages read this, so in v1 nothing in it may be renamed, removed or given another meaning. It is described
/// in <c>docs/embed.md</c>.
/// </remarks>
internal sealed record EmbedRecipe(
    string Status,
    double WorstDeviation,
    double Liters,
    IEnumerable<EmbedRecipe.Fertilizer> Fertilizers,
    IEnumerable<EmbedRecipe.InTank> Elements,
    IEnumerable<EmbedRecipe.Excess> Warnings)
{
    /// <summary>One bag and what to weigh of it. The id of one the visitor has typed in starts with <c>own-</c>.</summary>
    internal sealed record Fertilizer(string? Id, string Name, double Grams);

    /// <summary>What the finished solution holds, in ppm. The target is null for an element nobody asked for.</summary>
    internal sealed record InTank(string Element, double? Target, double Actual);

    /// <summary>What there is more of than is safe.</summary>
    internal sealed record Excess(string Element, double Actual, double Limit);

    /// <summary>Writes a recipe as JSON, with the names in the language of the calculator.</summary>
    public static string Write(Recipe recipe, Translations t) => JsonSerializer.Serialize(
        new EmbedRecipe(
            recipe.Status == RecipeStatus.Exact ? "exact" : "approximate",
            recipe.WorstDeviation,
            recipe.Mix.WaterLiters,
            recipe.Mix.Select(salt => new Fertilizer(salt.CatalogueId, t.Salt(salt), salt.Weight.Value)),
            recipe.Elements.Select(element => new InTank(element.Element, element.Target, element.Actual)),
            recipe.Warnings.Select(warning => new Excess(warning.Element, warning.Actual, warning.Limit))),
        EmbedJson.Default.EmbedRecipe);
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(EmbedRecipe))]
internal sealed partial class EmbedJson : JsonSerializerContext;
