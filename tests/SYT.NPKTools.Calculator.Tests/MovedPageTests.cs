using System.Text.Json;
using System.Text.RegularExpressions;
using AwesomeAssertions;
using SYT.NPKTools.Blazor.Localisation;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers the words of <c>web/moved/index.html</c>, the page left at the old address. It has to say them without the
/// application, so it has a copy, and a copy goes stale. What the page does is checked by <c>scripts/site-links.mjs</c>.
/// </summary>
public sealed partial class MovedPageTests
{
    private static readonly Dictionary<string, Dictionary<string, string>> Words = Read();

    private static Dictionary<string, Dictionary<string, string>> Read()
    {
        using StreamReader reader = new(typeof(MovedPageTests).Assembly.GetManifestResourceStream("moved.html")!);
        return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(
            WordsOnThePage().Match(reader.ReadToEnd()).Groups[1].Value)!;
    }

    [GeneratedRegex("""<script type="application/json" id="words">(.*?)</script>""", RegexOptions.Singleline)]
    private static partial Regex WordsOnThePage();

    /// <summary>Every language of the calculator, with nothing left out in any of them.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Words_AreThereInEveryLanguage()
    {
        Words.Keys.Should().BeEquivalentTo(Language.All.Select(language => language.Tag));
        Words.Values.Should().OnlyContain(words => words.Values.All(text => !string.IsNullOrWhiteSpace(text)))
            .And.AllSatisfy(words => words.Keys.Should().BeEquivalentTo(Words["en"].Keys));
    }

    /// <summary>
    /// The page says where to press to open the file, and somebody looks for exactly those words in the calculator.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void WhereToOpenTheFile_IsInTheWordsOfTheCalculator()
    {
        foreach (Language language in Language.All)
        {
            Dictionary<string, string> words = Words[language.Tag];
            Translations t = new();
            t.Use(language);

            words["openRecipe"].Should().Be($"{t["site.nav.calculator"]} → {t["storage.title"]} → {t["storage.open"]}");
            words["openFertilizers"].Should().Be($"{t["site.nav.fertilizers"]} → {t["fertilizers.open"]}");
        }
    }
}
