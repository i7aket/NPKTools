using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SYT.NPKTools.Fertilizers;

namespace SYT.NPKTools.Blazor;

/// <summary>
/// Everything a person typed in, in a form that can be stored, linked and filed.
/// </summary>
/// <remarks>
/// <para>
/// The app has no server, so there is nowhere to sync an account to. That leaves three mechanisms, and
/// they are not alternatives — each answers a different question:
/// </para>
/// <list type="bullet">
/// <item>
/// <b>Local storage</b> — "do not lose my work when I close the tab". Bound to one browser profile on
/// one origin, and cleared whenever site data is cleared. It cannot move between browsers; that is how
/// the browser works, not a shortcoming here.
/// </item>
/// <item>
/// <b>The link</b> — "let me carry this to another browser, or send it to someone". The whole setup
/// rides in the address, so a copied URL is the transfer. It also makes recipes bookmarkable.
/// </item>
/// <item>
/// <b>A file</b> — "let me keep several of these". Survives clearing site data and can be read and
/// edited by hand.
/// </item>
/// </list>
/// <para>
/// The link and the file encode the same state differently on purpose. A link must be short enough to
/// paste into a chat window, so it uses short keys and drops anything at its default. A file is an archive
/// someone may open in a text editor years later, so every field is spelled out.
/// </para>
/// </remarks>
public sealed class CalculatorState
{
    /// <summary>The target string, exactly as typed.</summary>
    [JsonPropertyName("target")]
    public string Target { get; set; } = string.Empty;

    /// <summary>Source water in ppm, keyed by element symbol. Elements at zero may be omitted.</summary>
    [JsonPropertyName("water")]
    public Dictionary<string, double> Water { get; set; } = [];

    /// <summary>
    /// The ticked salts, or null when the state says nothing about them: a built-in salt by its
    /// <see cref="Fertilizer.CatalogueId"/>, one of <see cref="CustomSalts"/> by its name.
    /// </summary>
    /// <remarks>
    /// Files written before the ids existed name the built-in ones too; <see cref="LegacyCatalogue.ToId"/>
    /// reads those.
    /// </remarks>
    [JsonPropertyName("salts")]
    public List<string>? Salts { get; set; }

    /// <summary>Litres per concentrate tank, or null for no concentrate.</summary>
    [JsonPropertyName("concentrateLiters")]
    public double? ConcentrateLiters { get; set; }

    /// <summary>The smallest step the grower's scales show, in grams, or null for the usual one.</summary>
    [JsonPropertyName("scaleGrams")]
    public double? ScaleGrams { get; set; }

    /// <summary>How the water was described. Absent in version 1, where it is inferred.</summary>
    [JsonPropertyName("waterMode")]
    public string? WaterMode { get; set; }

    /// <summary>The chosen water shape.</summary>
    [JsonPropertyName("waterPreset")]
    public string? WaterPresetId { get; set; }

    /// <summary>The meter reading, in whatever scale <see cref="WaterEcUnit"/> names.</summary>
    [JsonPropertyName("waterEc")]
    public double? WaterEc { get; set; }

    /// <summary>The scale the meter reading is in.</summary>
    [JsonPropertyName("waterEcUnit")]
    public string? WaterEcUnit { get; set; }

    /// <summary>General hardness in °dH, when measured.</summary>
    [JsonPropertyName("waterGh")]
    public double? WaterGh { get; set; }

    /// <summary>Carbonate hardness in °dKH, when measured.</summary>
    [JsonPropertyName("waterKh")]
    public double? WaterKh { get; set; }

    /// <summary>Whether the water is being acidified.</summary>
    [JsonPropertyName("acidEnabled")]
    public bool? AcidEnabled { get; set; }

    /// <summary>The chosen acid, or null when none is.</summary>
    [JsonPropertyName("acidId")]
    public string? AcidId { get; set; }

    /// <summary>The pH to reach.</summary>
    [JsonPropertyName("targetPh")]
    public double? TargetPh { get; set; }

    /// <summary>The pH of the untreated water.</summary>
    [JsonPropertyName("waterPh")]
    public double? WaterPh { get; set; }

    /// <summary>Salts the grower described themselves. Absent from links written before they existed.</summary>
    [JsonPropertyName("customSalts")]
    public List<CustomSalt> CustomSalts { get; set; } = [];

    // ---------------------------------------------------------------- file

    /// <summary>
    /// Writes the state as indented JSON, for a file someone might open and edit.
    /// </summary>
    /// <returns>The JSON text.</returns>
    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    /// <summary>
    /// Reads state from JSON, returning null rather than throwing on anything unreadable.
    /// </summary>
    /// <param name="json">The file's contents.</param>
    /// <returns>The state, or null when the text is not a state file.</returns>
    public static CalculatorState? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<CalculatorState>(json, JsonOptions);
        }
        catch (JsonException)
        {
            // A file someone picked by mistake is an everyday event, not an error worth a stack trace.
            return null;
        }
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    // ---------------------------------------------------------------- link

    /// <summary>
    /// Encodes the state into a URL fragment, compactly.
    /// </summary>
    /// <returns>The fragment, without a leading <c>#</c>.</returns>
    /// <remarks>
    /// Built-in salts are written by id, so a catalogue that has grown since still reads the same ones. How
    /// many salts there were comes last, which is how <see cref="FromFragment"/> notices a link that was cut
    /// short, wherever the cut fell.
    /// </remarks>
    public string ToFragment()
    {
        StringBuilder builder = new();
        builder.Append("v=3");

        if (!string.IsNullOrWhiteSpace(Target))
        {
            builder.Append("&t=").Append(Uri.EscapeDataString(Target));
        }

        // Only what was actually entered. Sixteen zeroes would triple the length of a link for water
        // nobody described.
        IEnumerable<string> water = Water
            .Where(pair => pair.Value != 0)
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => $"{pair.Key}:{pair.Value.ToString("G", CultureInfo.InvariantCulture)}");

        string waterPart = string.Join(",", water);
        if (waterPart.Length > 0)
        {
            builder.Append("&w=").Append(Uri.EscapeDataString(waterPart));
        }

        string count = string.Empty;
        if (Salts is not null)
        {
            // The ticked ones rather than the missing ones: a salt the catalogue gains later must not turn
            // up ticked in a link that never knew it. Sorted, so the same shelf is always the same link.
            List<string> own = [.. CustomSalts.Select(salt => salt.Name)];
            List<string> ids =
                [.. Salts.Except(own).Select(LegacyCatalogue.ToId).Distinct().Order(StringComparer.Ordinal)];
            builder.Append("&s=").Append(string.Join(".", ids.Select(Uri.EscapeDataString)));

            // The link carries its own custom salts, so their order here cannot change under it.
            IEnumerable<int> unticked = Enumerable.Range(0, own.Count).Where(index => !Salts.Contains(own[index]));
            Append(builder, "x", string.Join(".", unticked));

            count = $"&n={ids.Count + own.Count}";
        }

        if (ConcentrateLiters is { } litres)
        {
            builder.Append("&c=").Append(litres.ToString("G", CultureInfo.InvariantCulture));
        }

        Append(builder, "sg", ScaleGrams);

        // Since version 2. Each key is written only when it carries something, following the rule the older
        // keys already follow: a link has to stay short enough to paste into a chat window.
        Append(builder, "wm", WaterMode);
        Append(builder, "wp", WaterPresetId);
        Append(builder, "we", WaterEc);
        Append(builder, "wu", WaterEcUnit);
        Append(builder, "wg", WaterGh);
        Append(builder, "wk", WaterKh);

        if (AcidEnabled is true)
        {
            builder.Append("&ae=1");
        }

        Append(builder, "ay", AcidId);
        Append(builder, "ap", TargetPh);
        Append(builder, "aw", WaterPh);

        // One entry per custom salt, rather than one packed key, so a link stays legible when it is
        // truncated in a chat window and so a salt can be lost without taking the others with it.
        foreach (CustomSalt salt in CustomSalts)
        {
            string forms = string.Join(
                ";",
                salt.Percentages.Where(p => p.Value > 0)
                    .OrderBy(p => p.Key, StringComparer.Ordinal)
                    .Select(p => $"{p.Key}:{p.Value.ToString("R", CultureInfo.InvariantCulture)}"));

            // The separator is legal in a name and nowhere else, so that is the only place it is escaped.
            string name = salt.Name.Replace("~", "%7E", StringComparison.Ordinal);
            string entry = string.Join('~', name, salt.Formula ?? string.Empty, salt.Tank, forms);
            if (salt.SolubilityGramsPerLitre is { } solubility)
            {
                // Last, where a version that does not know the field ignores it.
                entry += $"~{solubility.ToString("R", CultureInfo.InvariantCulture)}";
            }

            builder.Append("&cs=").Append(Uri.EscapeDataString(entry));
        }

        // Nothing may follow it: a field after the count could be cut off, or cut in half, without a word.
        return builder.Append(count).ToString();
    }

    /// <summary>
    /// Decodes a URL fragment written by <see cref="ToFragment"/>.
    /// </summary>
    /// <param name="fragment">The fragment, with or without a leading <c>#</c>.</param>
    /// <returns>
    /// The state and whether the link arrived whole. <c>SaltsUsable</c> is false when it does not hold as many
    /// salts as it says. In version 3 anything at the end may then be missing too, so the caller should ask for
    /// the setup to be checked rather than pass off what is left of it as the sender's.
    /// </returns>
    public static (CalculatorState? State, bool SaltsUsable) FromFragment(string? fragment)
    {
        if (string.IsNullOrWhiteSpace(fragment))
        {
            return (null, true);
        }

        Dictionary<string, string> parts = new(StringComparer.Ordinal);

        // Custom salts are the one repeated key, so they are collected as they go by. The dictionary
        // below keeps only the last value for a key, which would silently drop all but one.
        List<string> customEntries = [];

        foreach (string pair in fragment.TrimStart('#').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int split = pair.IndexOf('=', StringComparison.Ordinal);
            if (split <= 0)
            {
                continue;
            }

            string key = pair[..split];
            string value = Uri.UnescapeDataString(pair[(split + 1)..]);

            if (key == "cs")
            {
                customEntries.Add(value);
            }
            else
            {
                parts[key] = value;
            }
        }

        // Every version ever written is read: a link somebody saved is a promise.
        if (!parts.TryGetValue("v", out string? version) || version is not ("1" or "2" or "3"))
        {
            return (null, true);
        }

        CalculatorState state = new()
        {
            Target = parts.GetValueOrDefault("t", string.Empty),
            ScaleGrams = Number(parts, "sg"),
            WaterMode = parts.GetValueOrDefault("wm"),
            WaterPresetId = parts.GetValueOrDefault("wp"),
            WaterEc = Number(parts, "we"),
            WaterEcUnit = parts.GetValueOrDefault("wu"),
            WaterGh = Number(parts, "wg"),
            WaterKh = Number(parts, "wk"),
            AcidEnabled = parts.ContainsKey("ae") ? true : null,
            AcidId = parts.GetValueOrDefault("ay"),
            TargetPh = Number(parts, "ap"),
            WaterPh = Number(parts, "aw"),
        };

        List<string> own = [];
        foreach (string entry in customEntries)
        {
            string[] fields = entry.Split('~');
            string name = fields[0].Replace("%7E", "~", StringComparison.Ordinal);

            // Counted even when the rest turns out to be unreadable, so the salts after it keep theirs.
            own.Add(name);
            if (fields.Length < 3)
            {
                continue;
            }

            CustomSalt salt = new()
            {
                Name = name,
                Formula = string.IsNullOrWhiteSpace(fields[1]) ? null : fields[1],
                Tank = Enum.TryParse(fields[2], out ConcentrateType tank) ? tank : ConcentrateType.A,
            };

            if (fields.Length > 3)
            {
                foreach (string form in fields[3].Split(';', StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] halves = form.Split(':', 2);
                    if (halves.Length == 2 &&
                        TryNumber(halves[1], out double percent))
                    {
                        salt.Percentages[halves[0]] = percent;
                    }
                }
            }

            if (fields.Length > 4 &&
                TryNumber(fields[4], out double solubility) &&
                solubility > 0)
            {
                salt.SolubilityGramsPerLitre = solubility;
            }

            state.CustomSalts.Add(salt);
        }

        if (parts.TryGetValue("w", out string? water))
        {
            foreach (string entry in water.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] halves = entry.Split(':', 2);
                if (halves.Length == 2 &&
                    TryNumber(halves[1], out double value))
                {
                    state.Water[halves[0]] = value;
                }
            }
        }

        if (parts.TryGetValue("c", out string? concentrate) &&
            TryNumber(concentrate, out double litres))
        {
            state.ConcentrateLiters = litres;
        }

        // A link cut short before its count has none, which is not a count of zero.
        int count = int.TryParse(
            parts.GetValueOrDefault("n"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int written)
            ? written
            : -1;

        HashSet<int> excluded = [];
        if (parts.TryGetValue("x", out string? raw))
        {
            foreach (string index in raw.Split('.', StringSplitOptions.RemoveEmptyEntries))
            {
                if (int.TryParse(index, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                {
                    excluded.Add(parsed);
                }
            }
        }

        if (version == "3")
        {
            if (!parts.TryGetValue("s", out string? shelf))
            {
                return (state, false);
            }

            string[] ids = shelf.Split('.', StringSplitOptions.RemoveEmptyEntries);
            state.Salts = [.. ids, .. own.Where((_, index) => !excluded.Contains(index))];
            return (state, count == ids.Length + own.Count);
        }

        // Versions 1 and 2 counted positions in the catalogue of their day, own salts after it. A count that
        // does not match says nothing about which salts were meant, so the shelf is left out. Names rather than
        // ids, as in the files of that time: no salt of somebody's own could have one of these.
        List<string> positions = [.. LegacyCatalogue.Salts.Select(salt => salt.Name), .. own];
        if (count != positions.Count)
        {
            return (state, false);
        }

        state.Salts = [.. positions.Where((_, index) => !excluded.Contains(index))];
        return (state, true);
    }

    private static void Append(StringBuilder builder, string key, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            builder.Append('&').Append(key).Append('=').Append(Uri.EscapeDataString(value));
        }
    }

    // "R" rather than "G": a round-trippable form, so a meter reading typed to two decimals comes back
    // as the same double rather than as one a hair below it.
    private static void Append(StringBuilder builder, string key, double? value)
    {
        if (value is { } number)
        {
            builder.Append('&').Append(key).Append('=')
                .Append(number.ToString("R", CultureInfo.InvariantCulture));
        }
    }

    // "1e999" parses, as infinity, and JSON has no way to write that: the page would throw on the next save.
    private static bool TryNumber(string raw, out double value) =>
        double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);

    private static double? Number(Dictionary<string, string> parts, string key) =>
        parts.TryGetValue(key, out string? raw) &&
        TryNumber(raw, out double value)
            ? value
            : null;
}
