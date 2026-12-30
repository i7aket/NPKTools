using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Blazor.Localisation;
using SYT.NPKTools.Calculator.Embed;
using SYT.NPKTools.Catalog;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers the calculator in a frame on somebody else's page: the example that is there first, and what the page around the
/// frame may ask for and is told. The scripts and the headers are checked in Chrome, by <c>scripts/site-embed.mjs</c>.
/// </summary>
public sealed class EmbedTests : BunitContext
{
    private readonly Frame _frame = new();

    public EmbedTests()
    {
        Services.AddSingleton<IJSRuntime>(_frame);
        SetRendererInfo(new RendererInfo("WebAssembly", true));
    }

    /// <summary>frame.js, as far as the page needs it: it says what is wanted as soon as the page is there.</summary>
    private sealed class Frame : IJSInProcessRuntime
    {
        public (string? Language, string? Target, string? List) Wanted { get; set; }

        public List<string?> Recipes { get; } = [];

        public JsonElement Last => JsonDocument.Parse(Recipes[^1]!).RootElement;

        public TResult Invoke<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TResult>(string identifier, params object?[]? args)
        {
            switch (identifier)
            {
                case "npktools.connect":
                    ((DotNetObjectReference<EmbedPage>)args![0]!).Value.Init(Wanted.Language, Wanted.Target, Wanted.List);
                    break;
                case "npktools.recipe":
                    Recipes.Add((string?)args![0]);
                    break;
                case "npktools.shown":
                    break;
                default:
                    throw new InvalidOperationException($"The frame has no {identifier}.");
            }

            return default!;
        }

        public ValueTask<TValue> InvokeAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TValue>(
            string identifier, object?[]? args) => identifier.EndsWith(".focusBySelector", StringComparison.Ordinal)
                ? default // Of the router itself, on every page.
                : throw new InvalidOperationException($"The calculator in a frame needs no {identifier}.");

        public ValueTask<TValue> InvokeAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TValue>(
            string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<TValue>(identifier, args);
    }

    private IRenderedComponent<EmbedPage> Open(string tag = "en", string? language = null, string? target = null, string? list = null)
    {
        _frame.Wanted = (language, target, list);
        return Render<EmbedPage>(p => p.Add(page => page.Tag, tag));
    }

    private static string Title(IRenderedComponent<EmbedPage> page) => page.Find(".npk-recipe h2").TextContent;

    private static int Offered(IRenderedComponent<EmbedPage> page) => page.FindAll(".npk-salt-row").Count;

    private static readonly string Shop = FertilizerCatalog.Write(
        [.. FertilizerCatalog.BuiltIn.Where(salt => salt.Id is "potassium-nitrate" or "calcium-nitrate-greenhouse")]);

    /// <summary>Every language of the calculator.</summary>
    public static TheoryData<string> Languages => [.. Language.All.Select(language => language.Tag)];

    /// <summary>
    /// The button starts the whole application, at whatever address the frame has. The one without a language is the one that a
    /// frame written by hand has, and it is English.
    /// </summary>
    /// <param name="tag">The language in the address, or nothing.</param>
    [Theory]
    [InlineData("")]
    [MemberData(nameof(Languages))]
    [Trait("Category", "Unit")]
    public void EveryAddressOfTheFrame_IsTheCalculator(string tag)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo($"embed/v1/{tag}{(tag.Length > 0 ? "/" : null)}");

        IRenderedComponent<App> app = Render<App>();

        app.FindComponent<EmbedPage>().FindAll(".npk-recipe h2").Should().ContainSingle();
        app.FindComponent<NpkCalculator>().Instance.Language.Should().Be(tag.Length > 0 ? tag : "en");
        app.FindAll("header").Should().BeEmpty("the header of the site is not for a frame");
    }

    /// <summary>
    /// The recipe in the page is worked out while the site is built, and the one of the calculator in the browser. Somebody
    /// who weighs out the first and then presses the button has to find the same grams.
    /// </summary>
    /// <param name="tag">The language.</param>
    [Theory]
    [MemberData(nameof(Languages))]
    [Trait("Category", "Unit")]
    public void TheExample_IsTheRecipeTheCalculatorOpensWith(string tag)
    {
        IRenderedComponent<EmbedExample> example = Render<EmbedExample>(p => p.Add(e => e.Tag, tag));
        IRenderedComponent<EmbedPage> calculator = Open(tag);

        foreach (string part in new[] { ".npk-recipe h2", ".npk-pill", ".npk-weigh", ".npk-result", ".npk-facts", ".npk-stock" })
        {
            string text = example.Find(part).TextContent;
            text.Should().NotBeNullOrWhiteSpace();
            calculator.Find(part).TextContent.Should().Be(text, because: part);
        }

        example.Find("button").TextContent.Should().NotBe("embed.start");
        example.FindAll("input, select").Should().BeEmpty("nothing on it would work yet");
    }

    /// <summary>
    /// Whoever sees only the frame can find out who runs it and what it does not promise. Those pages refuse to be shown in
    /// a frame, so each of them opens in a tab.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TheLinksBelow_OpenInATab()
    {
        AngleSharp.Dom.IElement[][] footers =
            [[.. Render<EmbedExample>(p => p.Add(e => e.Tag, "en")).FindAll("footer a")], [.. Open().FindAll("footer a")]];

        footers.Should().AllSatisfy(links =>
        {
            links.Select(link => link.GetAttribute("href"))
                .Should().Equal(string.Empty, "https://mixsystems.net/legal", "https://mixsystems.net/privacy", "legal");
            links.Should().OnlyContain(link => link.GetAttribute("target") == "_blank");
        });
    }

    /// <summary>The page around the frame says what it wants before the first thing is drawn, so nothing flickers.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void WhatThePageAsksFor_IsThereFromTheStart()
    {
        IRenderedComponent<EmbedPage> page = Open("en", "de", "N=150 K=210 Ca=160 L=40", Shop);

        _frame.Recipes.Should().ContainSingle("there was no other calculator before this one");
        Title(page).Should().Be("Rezept für 40 L");
        Offered(page).Should().Be(2);
        page.FindAll(".npk-warn").Should().NotContain(notice => notice.TextContent.Contains("Düngerliste"));
    }

    /// <summary>
    /// The page can change its mind. For another language the visitor keeps what is typed in, and being asked the same again
    /// is no reason to begin anew: a component for React asks whenever something around it is drawn.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task AnotherLanguage_KeepsWhatIsTypedIn()
    {
        IRenderedComponent<EmbedPage> page = Open("en", null, null, Shop);
        page.Find("[id$='-liters']").Change("37");

        await page.InvokeAsync(() => page.Instance.Init("es", null, Shop));
        Title(page).Should().Be("Receta para 37 L");
        page.Find("footer").TextContent.Should().Contain("Aviso legal");

        await page.InvokeAsync(() => page.Instance.Init("es", null, null));
        Title(page).Should().Be("Receta para 100 L");
        Offered(page).Should().Be(39);
    }

    /// <summary>
    /// A list that cannot be used does not take the calculator down with it, and the visitor hears that these are not the
    /// fertilizers of the site.
    /// </summary>
    /// <param name="list">What the site sent.</param>
    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("""{"schema":"npktools-fertilizers","version":1,"items":[{"id":"bad","name":"Bad","kind":"solid","label":[{"nutrient":"Ca","as":"element","percent":190}]}]}""")]
    [Trait("Category", "Unit")]
    public void AListThatCannotBeUsed_IsSaidToBeSo(string list)
    {
        IRenderedComponent<EmbedPage> page = Open(list: list);

        page.Find(".npk-warn").TextContent.Should().Contain("it could not be read");
        Offered(page).Should().Be(39);
    }

    /// <summary>More than 200 KB or 200 fertilizers is refused like any other file.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void AListThatIsTooLong_IsRefused()
    {
        Offered(Open(list: Shop + new string(' ', FertilizerCatalog.MaxBytes))).Should().Be(39);
    }

    /// <summary>A target nobody can read leaves the usual one, without an error for a visitor who has not typed it.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ATargetThatCannotBeRead_IsIgnored()
    {
        IRenderedComponent<EmbedPage> page = Open(target: "nonsense");

        Title(page).Should().Be("Recipe for 100 L");
        page.FindAll(".npk-error").Should().BeEmpty();
    }

    /// <summary>
    /// The recipe that the page around the frame gets, field by field. Other people's pages read these names, so a change
    /// that turns this red belongs in v2.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TheRecipe_IsToldInTheFormatOfV1()
    {
        Open("de", target: "N=150 P=50 K=210 Ca=160 Mg=50 B=10 L=100");

        JsonElement recipe = _frame.Last;
        recipe.EnumerateObject().Select(field => field.Name)
            .Should().Equal("status", "worstDeviation", "liters", "fertilizers", "elements", "warnings");
        recipe.GetProperty("status").GetString().Should().Be("exact");
        recipe.GetProperty("worstDeviation").GetDouble().Should().BeLessThan(0.001);
        recipe.GetProperty("liters").GetDouble().Should().Be(100);

        JsonElement boron = recipe.GetProperty("fertilizers").EnumerateArray().Single(salt => salt.GetProperty("id").GetString() == "boric-acid");
        boron.EnumerateObject().Select(field => field.Name).Should().Equal("id", "name", "grams");
        boron.GetProperty("name").GetString().Should().Be("Borsäure");

        // 10 ppm in 100 L is 1 g of boron, and H3BO3 is 10.81 / 61.83 of it.
        boron.GetProperty("grams").GetDouble().Should().BeApproximately(61.83 / 10.81, 0.01);

        JsonElement[] elements = [.. recipe.GetProperty("elements").EnumerateArray()];
        elements[0].GetRawText().Should().StartWith("""{"element":"N","target":150,"actual":1""");
        elements.Single(element => element.GetProperty("element").GetString() == "S").GetProperty("target").ValueKind.Should().Be(JsonValueKind.Null);

        recipe.GetProperty("warnings").EnumerateArray().Single().GetRawText().Should().MatchRegex("""^\{"element":"B","actual":(10|9\.9+|10\.0+)\d*,"limit":1\}$""");
    }

    /// <summary>Without a recipe the page is told so, or it would go on showing one for another target.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void NoRecipe_IsToldAsWell()
    {
        IRenderedComponent<EmbedPage> page = Open();
        _frame.Recipes.Should().ContainSingle().Which.Should().NotBeNull();

        page.Find("[id$='-liters']").Change("0");

        _frame.Recipes[^1].Should().BeNull();
    }

    /// <summary>embed.js goes straight to the page in the right language, so it has the list too.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TheScript_KnowsEveryLanguage()
    {
        using StreamReader reader = new(typeof(EmbedTests).Assembly.GetManifestResourceStream("embed.js")!);

        reader.ReadToEnd().Should().Contain($"languages = [{string.Join(", ", Language.All.Select(language => $"'{language.Tag}'"))}];");
    }
}
