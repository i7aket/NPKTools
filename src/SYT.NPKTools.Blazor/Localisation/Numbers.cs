using System.Globalization;

namespace SYT.NPKTools.Blazor.Localisation;

/// <summary>
/// Reads a number the way a grower types it, and writes one the same way in every language.
/// </summary>
/// <remarks>
/// <para>
/// Parsing is tolerant, display is not. Half of Europe types a comma for the decimal point, so the
/// comma is accepted — explicitly, which is the safe way. What the app was built to avoid is a
/// culture-aware parser deciding a comma means thousands and reading 1,5 grams as 15; deciding for
/// ourselves that a comma is always a decimal point cannot do that.
/// </para>
/// <para>
/// Output stays invariant with a dot everywhere. A recipe is a set of weights that gets read aloud,
/// photographed and pasted across borders, and one unambiguous form is worth more there than local
/// familiarity.
/// </para>
/// </remarks>
public static class Numbers
{
    /// <summary>
    /// Reads a number, reporting whether it could.
    /// </summary>
    /// <param name="value">What was typed, from a change event.</param>
    /// <param name="result">The number, or zero when it could not be read.</param>
    /// <returns><see langword="true"/> when the input was a number.</returns>
    public static bool TryParse(object? value, out double result)
    {
        result = 0;

        string? text = value?.ToString();
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        // Spaces group digits in most of these languages, including the non-breaking and narrow
        // no-break kinds a spreadsheet pastes in.
        string cleaned = text
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace(',', '.');

        // Two separators is not a number anybody meant.
        if (cleaned.IndexOf('.', StringComparison.Ordinal) != cleaned.LastIndexOf('.'))
        {
            return false;
        }

        // 1e999 reads as infinity, and "NaN" as itself. Nobody has either on a shelf.
        return double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out result)
               && double.IsFinite(result);
    }

    /// <summary>
    /// Reads a number, treating anything unreadable or negative as zero.
    /// </summary>
    /// <param name="value">What was typed.</param>
    /// <returns>The number, or zero.</returns>
    public static double ParseOrZero(object? value) =>
        TryParse(value, out double parsed) && parsed >= 0 ? parsed : 0;

    /// <summary>
    /// Reads a number, keeping the difference between empty and zero.
    /// </summary>
    /// <param name="value">What was typed.</param>
    /// <returns>The number, or null when the field was empty or unreadable.</returns>
    /// <remarks>
    /// An unmeasured drop test is not a measurement of zero, and the water estimator treats the two
    /// differently.
    /// </remarks>
    public static double? ParseOrNull(object? value) =>
        TryParse(value, out double parsed) && parsed >= 0 ? parsed : null;

    /// <summary>
    /// Writes a figure for the value of a number field, which takes a dot in every language.
    /// </summary>
    /// <param name="value">The figure, or null for an empty field.</param>
    /// <returns>The figure in full, or null.</returns>
    /// <remarks>
    /// Razor writes a bare number in the culture of the application, and a browser shows nothing at all for
    /// <c>7,6</c> in a field of this type.
    /// </remarks>
    public static string? Field(double? value) => value?.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Writes a quantity with the digits it deserves, never rounding one that is there down to nothing.
    /// </summary>
    /// <param name="value">The quantity.</param>
    /// <returns>One decimal from 10 up, two from 1 up, and two significant digits below that.</returns>
    public static string Show(double value)
    {
        double size = Math.Abs(value);
        int decimals = size switch
        {
            >= 10 => 1,
            >= 1 or 0 => 2,
            _ => 1 - (int)Math.Floor(Math.Log10(size)),
        };

        return value.ToString($"0.{new string('#', decimals)}", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Writes a weight, in milligrams when it is under a gram.
    /// </summary>
    /// <param name="grams">The weight in grams.</param>
    /// <returns>The figure and its unit.</returns>
    public static string Weight(double grams) => grams < 1 ? $"{Show(grams * 1000)} mg" : $"{Show(grams)} g";
}
