using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using SYT.NPKTools.Blazor.Localisation;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers the site around the calculator: who runs it, what it keeps and what it does not promise. The whole application
/// is rendered, because a page that no address leads to says nothing to anybody.
/// </summary>
public sealed class SiteTests : BunitContext
{
    private const string Operator = "BezKordoniv OÜ";

    private static readonly string[] OfTheOperator = ["https://mixsystems.net/legal", "https://mixsystems.net/privacy"];

    public SiteTests()
    {
        Services.AddSingleton<IJSRuntime>(new MemoryBrowser());
        SetRendererInfo(new RendererInfo("WebAssembly", true));
    }

    private IRenderedComponent<App> Open(string path, string language = "en")
    {
        Services.GetRequiredService<BunitNavigationManager>().NavigateTo(path);
        IRenderedComponent<App> site = Render<App>();
        site.Find("select.language").Change(language);
        return site;
    }

    private static string[] Links(IRenderedComponent<App> site, string within) =>
        [.. site.FindAll($"{within} a").Select(link => link.GetAttribute("href")!)];

    /// <summary>Every language of the site.</summary>
    public static TheoryData<string> Languages => [.. Language.All.Select(language => language.Tag)];

    /// <summary>
    /// The operator is one click away from every page, the one for an unknown address included.
    /// </summary>
    /// <param name="path">The page.</param>
    [Theory]
    [InlineData("")]
    [InlineData("fertilizers")]
    [InlineData("legal")]
    [InlineData("no-such-page")]
    [Trait("Category", "Unit")]
    public void Footer_OnEveryPage_LeadsToTheOperatorAndTheLegalPage(string path)
    {
        Links(Open(path), "footer").Should().Equal([.. OfTheOperator, "legal"]);
    }

    /// <summary>
    /// The calculator is left open: a fertilizer that is only half typed in is not stored yet, and would be lost.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void LinksToTheOperator_OpenBesideTheCalculator()
    {
        Open("legal").FindAll("a[href^='https://mixsystems.net']").Should().HaveCount(4)
            .And.OnlyContain(link => link.GetAttribute("target") == "_blank" && link.GetAttribute("rel") == "noopener");
    }

    /// <summary>
    /// The page says all of it in every language: who runs the site, what the browser keeps and which button deletes that,
    /// what is not promised, and whose the names are.
    /// </summary>
    /// <param name="language">The language.</param>
    [Theory]
    [MemberData(nameof(Languages))]
    [Trait("Category", "Unit")]
    public void LegalPage_InEveryLanguage_SaysAllOfIt(string language)
    {
        IRenderedComponent<App> site = Open("legal", language);
        Translations t = new();
        t.Use(Language.Match(language));

        site.FindAll("main section > h2").Select(heading => heading.TextContent).Should().HaveCount(4).And.OnlyHaveUniqueItems();
        Links(site, "main").Should().Equal(OfTheOperator);

        string[] sections = [.. site.FindAll("main section").Select(section => section.TextContent)];
        sections[0].Should().Contain(Operator);
        sections[1].Should().Contain(t["storage.forget"]).And.Contain(t["storage.title"]).And.Contain("Cloudflare");
        sections[2].Should().Contain(Operator).And.Contain("EC").And.Contain("pH");
        sections[3].Should().Contain(Operator);

        site.Markup.Should().NotMatchRegex(@"\{\d\}").And.NotMatchRegex(@">\s*(site|legal)\.[a-z.]+\s*<");
    }

    /// <summary>No paragraph has been left in the language it was copied from.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void LegalPage_IsTranslatedToTheLastParagraph()
    {
        string[] paragraphs =
        [
            .. Language.All.SelectMany(language => Open("legal", language.Tag).FindAll("main section p"))
                .Select(paragraph => paragraph.TextContent.Trim()),
        ];

        paragraphs.Should().HaveCountGreaterThan(8 * Language.All.Count).And.OnlyHaveUniqueItems();
    }
}
