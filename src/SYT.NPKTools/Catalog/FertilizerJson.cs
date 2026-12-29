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
                new ExactWord<FertilizerKind>(("solid", FertilizerKind.Solid), ("liquid", FertilizerKind.Liquid)),
                new ExactWord<LabelBasis>(("element", LabelBasis.Element), ("oxide", LabelBasis.Oxide)),
                new ExactWord<ConcentrateType>(("A", ConcentrateType.A), ("B", ConcentrateType.B)),
            },
        }.GetTypeInfo(typeof(FertilizerFileContent));

    /// <summary>
    /// One of the words of the format and nothing else. <see cref="JsonStringEnumConverter{TEnum}"/> takes any case, and
    /// makes one value of "element, oxide".
    /// </summary>
    private sealed class ExactWord<T>(params (string Word, T Value)[] words) : JsonConverter<T>
        where T : struct, Enum
    {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String)
            {
                foreach ((string word, T value) in words)
                {
                    if (reader.ValueTextEquals(word))
                    {
                        return value;
                    }
                }
            }

            // Without a message of its own the serializer writes one that says where.
            throw new JsonException();
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
            writer.WriteStringValue(words.First(pair => pair.Value.Equals(value)).Word);
    }
}
