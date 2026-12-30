using System.Globalization;
using System.Text.RegularExpressions;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Blazor.Localisation;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers the stylesheet as a guest on somebody else's page. A stylesheet has no walls of its own: one rule for every
/// button, or one class called "card", changes the page it is on or is changed by it.
/// </summary>
public sealed partial class StylesheetTests : BunitContext
{
    private static readonly string Css = Read();

    public StylesheetTests() => SetRendererInfo(new RendererInfo("Server", true));

    private static string Read()
    {
        using StreamReader reader = new(typeof(StylesheetTests).Assembly.GetManifestResourceStream("npktools.css")!);
        return Comment().Replace(reader.ReadToEnd(), string.Empty);
    }

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex(@"[^{};]+(?=\{)")]
    private static partial Regex Prelude();

    /// <summary>A comma between selectors, not one inside :not().</summary>
    [GeneratedRegex(@",(?![^()]*\))")]
    private static partial Regex Comma();

    [GeneratedRegex(@"(?<![\w-])--[\w-]+")]
    private static partial Regex Variable();

    [GeneratedRegex(@"(--[\w-]+)\s*:\s*([^;]+);")]
    private static partial Regex Declaration();

    private static string[] Preludes => [.. Prelude().Matches(Css).Select(m => m.Value.Trim())];

    /// <summary>Every rule stops at the calculator: nothing for the page, its body or its buttons.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EveryRule_IsForTheCalculatorAlone()
    {
        string[] selectors = [.. Preludes.Where(p => p[0] != '@').SelectMany(p => Comma().Split(p)).Select(s => s.Trim())];

        selectors.Should().HaveCountGreaterThan(100)
            .And.OnlyContain(s => s == ":where(.npk)" || s == ".npk" || s == ".npk:lang(tr)" || s.StartsWith(".npk.npk ", StringComparison.Ordinal));
    }

    /// <summary>
    /// The layout follows the width of the calculator: in a narrow column of a wide window it is a narrow calculator.
    /// </summary>
    /// <remarks>It also keeps out what has one name for the whole page whoever defines it, such as keyframes and fonts.</remarks>
    [Fact]
    [Trait("Category", "Unit")]
    public void TheLayout_NeverAsksHowWideTheWindowIs()
    {
        Preludes.Where(p => p[0] == '@').Should().Contain(p => p.StartsWith("@container npk ", StringComparison.Ordinal))
            .And.OnlyContain(p => p.StartsWith("@container ", StringComparison.Ordinal)
                || p == "@media (pointer: coarse)" || p == "@media (prefers-reduced-motion: reduce)" || p == "@media print");
    }

    /// <summary>
    /// A container has no width of its own, so in a dialog or a float, which take theirs from what is inside, the
    /// calculator would be nothing wide. It has to say one, and still fit a grid that is narrower.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void AsAContainer_ItStillHasAWidthToAskFor()
    {
        string guest = Css[Css.IndexOf(":where(.npk) {", StringComparison.Ordinal)..];
        guest = guest[..guest.IndexOf('}', StringComparison.Ordinal)];

        guest.Should().MatchRegex(@"\scontain-intrinsic-inline-size:\s*[1-9]\d*px;").And.MatchRegex(@"\smin-width:\s*0;");
    }

    /// <summary>
    /// The chosen button of a row is told apart by aria-pressed alone, by a screen reader and by the stylesheet, and
    /// the choice moves with the click.
    /// </summary>
    /// <param name="group">The name of the row.</param>
    /// <param name="buttons">How many there are.</param>
    [Theory]
    [InlineData("water.mode.aria", 4)]
    [InlineData("fertilizer.kind", 2)]
    [InlineData("fertilizer.basis", 3)]
    [Trait("Category", "Unit")]
    public void TheChosenButton_SaysItIsPressed(string group, int buttons)
    {
        IRenderedComponent<NpkCalculator> page = Full();
        string selector = $".npk-segmented[aria-label='{new Translations()[group]}'] > button";

        page.FindAll(selector).Should().HaveCount(buttons);
        for (int i = 0; i < buttons; i++)
        {
            page.FindAll(selector)[i].Click();

            page.FindAll(selector).Select(b => b.GetAttribute("aria-pressed"))
                .Should().Equal(Enumerable.Range(0, buttons).Select(n => n == i ? "true" : "false"));
        }

        Css.Should().Contain(".npk-segmented > button[aria-pressed=\"true\"]");
    }

    /// <summary>The ✕ beside a salt of the grower's own has a name: a screen reader would say "multiplication x".</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TheCrossBesideASaltOfYourOwn_HasAName()
    {
        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p.Add(
            c => c.InitialState, CalculatorState.FromFragment("v=3&s=potassium-nitrate&n=1&cs=My%20bag~KNO3~A~").State));

        page.Find("button.npk-tiny").GetAttribute("aria-label").Should().Be(new Translations().Format("fertilizers.delete.aria", "My bag"));
    }

    /// <summary>
    /// Every variable has our name on it, and is there: with a misspelt one the browser drops the whole line in silence.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EveryVariable_IsOursAndDefined()
    {
        string[] defined = [.. Declaration().Matches(Css).Select(m => m.Groups[1].Value)];
        string[] used = [.. Variable().Matches(Css + Full().Markup).Select(m => m.Value).Distinct()];

        used.Should().OnlyContain(name => name.StartsWith("--npk-", StringComparison.Ordinal))
            .And.BeSubsetOf([.. defined, "--npk-cols"]);
    }

    /// <summary>Every class has our name on it, or a "card" of the page's own would dress up as ours and the reverse.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void EveryClass_IsOurs()
    {
        string[] classes = [.. Full().FindAll(".npk, .npk *").SelectMany(e => e.ClassList).Distinct()];

        classes.Should().HaveCountGreaterThan(40)
            .And.OnlyContain(name => name == "npk" || name.StartsWith("npk-", StringComparison.Ordinal));
    }

    /// <summary>
    /// Everything there is to read stands out from what it is on by 4.5 to 1, light and dark, which is what WCAG 2.2 AA
    /// asks of small text.
    /// </summary>
    /// <param name="text">The colour of the words.</param>
    /// <param name="background">The colour behind them.</param>
    [Theory]
    [InlineData("ink", "surface")]
    [InlineData("ink", "muted")]
    [InlineData("ink", "warning-soft")]
    [InlineData("ink", "danger-soft")]
    [InlineData("ink", "advice-soft")]
    [InlineData("ink-muted", "surface")]
    [InlineData("ink-muted", "muted")]
    [InlineData("link", "surface")]
    [InlineData("warning-ink", "surface")]
    [InlineData("on-brand", "brand")]
    [InlineData("surface", "n")]
    [InlineData("surface", "p")]
    [InlineData("surface", "k")]
    [InlineData("surface", "ca")]
    [InlineData("surface", "mg")]
    [InlineData("surface", "s")]
    [InlineData("surface", "micro")]
    [Trait("Category", "Unit")]
    public void Words_StandOutInBothThemes(string text, string background)
    {
        foreach (bool dark in new[] { false, true })
        {
            double one = Luminance(text, dark), other = Luminance(background, dark);
            ((Math.Max(one, other) + 0.05) / (Math.Min(one, other) + 0.05)).Should().BeGreaterThanOrEqualTo(4.5, dark ? "dark" : "light");
        }
    }

    private static double Luminance(string name, bool dark)
    {
        string value = Declaration().Matches(Css).Single(m => m.Groups[1].Value == $"--npk-{name}").Groups[2].Value;
        string[] colours = [.. value.Split('#').Skip(1).Select(c => c[..6])];
        int rgb = int.Parse(colours[dark ? ^1 : 0], NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        double Linear(int shift)
        {
            double channel = ((rgb >> shift) & 0xFF) / 255.0;
            return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Linear(16)) + (0.7152 * Linear(8)) + (0.0722 * Linear(0));
    }

    // As much of it at once as there is: an approximate recipe with bottles and warnings, hard water, acid, and the
    // form for a salt of one's own.
    private IRenderedComponent<NpkCalculator> Full()
    {
        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p.Add(c => c.InitialState, CalculatorState.FromFragment(
            "v=3&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20Fe%3D2%20B%3D10%20L%3D10"
            + "&s=calcium-nitrate-greenhouse.potassium-nitrate.monopotassium-phosphate.magnesium-sulfate.boric-acid.iron-edta&n=6"
            + "&wm=ConductivityWithTests&wp=CalciumBicarbonateHard&we=0.8&wg=12.5&wk=9.5&aw=7.6&ap=5.8&ae=1&ay=Nitric60").State));
        page.Find(".npk-salt-list").ParentElement!.QuerySelectorAll(".npk-button-row button")[2].Click();
        return page;
    }
}
