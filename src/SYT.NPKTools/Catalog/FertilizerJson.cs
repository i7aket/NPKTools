using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Text.Unicode;
using SYT.NPKTools.Fertilizers;

namespace SYT.NPKTools.Catalog;

/// <summary>The whole file.</summary>
internal sealed record FertilizerFileContent(string Schema, int Version, IReadOnlyList<FertilizerDefinition> Items);

/// <summary>
/// How a file is read and written.
/// </summary>
/// <remarks>
/// Strict on purpose. A misspelt field that is skipped takes a chelating agent or a density with it, and nobody hears of
/// it. A rule can be relaxed later without breaking a file, but not tightened. The code is generated, so that it works in an
/// application that is trimmed.
/// </remarks>
[JsonSourceGenerationOptions(
    AllowDuplicateProperties = false,
    NewLine = "\n",
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    WriteIndented = true)]
[JsonSerializable(typeof(FertilizerFileContent))]
internal sealed partial class FertilizerJsonContext : JsonSerializerContext;

/// <summary>What the attribute on <see cref="FertilizerJsonContext"/> has no words for.</summary>
internal static class FertilizerJson
{
    public static JsonTypeInfo<FertilizerFileContent> Content { get; } =
        (JsonTypeInfo<FertilizerFileContent>)new JsonSerializerOptions(FertilizerJsonContext.Default.Options)
        {
            // Every alphabet as it is, for whoever opens the file. What means something in HTML is still escaped.
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
            Converters =
            {
                new JsonStringEnumConverter<FertilizerKind>(JsonNamingPolicy.CamelCase, allowIntegerValues: false),
                new JsonStringEnumConverter<LabelBasis>(JsonNamingPolicy.CamelCase, allowIntegerValues: false),
                new JsonStringEnumConverter<ConcentrateType>(namingPolicy: null, allowIntegerValues: false),
            },
        }.GetTypeInfo(typeof(FertilizerFileContent));
}
