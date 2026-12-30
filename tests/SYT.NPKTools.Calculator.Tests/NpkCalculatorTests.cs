using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using NSubstitute;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Blazor.Components;
using SYT.NPKTools.Blazor.Localisation;
using SYT.NPKTools.Recipes;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers the calculator as a guest on somebody else's page: more than one of it, in an application with a culture
/// and an address of its own, that has registered nothing for it.
/// </summary>
/// <remarks>
/// The fake browser is strict: a call to JavaScript that a test does not expect fails it. So every test that sets up
/// no script also says that the calculator needs none.
/// </remarks>
public sealed partial class NpkCalculatorTests : BunitContext
{
    private const string Script = "./_content/SYT.NPKTools.Blazor/storage.js";

    private const string HardWater = "&wm=ConductivityWithTests&wp=CalciumBicarbonateHard&we=0.8&wg=12.5&wk=9.5&aw=7.6&ap=5.8";

    public NpkCalculatorTests() => SetRendererInfo(new RendererInfo("Server", true));

    /// <summary>What a browser accepts in a number field. Anything else it shows as an empty one.</summary>
    [GeneratedRegex(@"^-?\d+(\.\d+)?([eE][-+]?\d+)?$")]
    private static partial Regex NumberInHtml();

    [GeneratedRegex("npk-[0-9a-f]{8}|blazor:[^ =]+=\"[^\"]*\"")]
    private static partial Regex Instance();

    /// <summary>The markup without what differs between two calculators that look the same.</summary>
    private static string Plain(string markup) => Instance().Replace(markup, string.Empty);

    private static CalculatorState State(string fragment) => CalculatorState.FromFragment("v=3&s=potassium-nitrate&n=1&" + fragment).State!;

    private static IElement Field(IRenderedComponent<IComponent> page, string name) => page.Find($"[id$='-{name}']");

    private static string Titles(IRenderedComponent<IComponent> page) =>
        string.Join('|', page.FindAll(".npk-card > h2").Select(h => h.TextContent));

    private BunitJSModuleInterop Browser(string key = "mine", CalculatorState? remembered = null)
    {
        BunitJSModuleInterop script = JSInterop.SetupModule(Script);
        script.Setup<string?>("load", key).SetResult(remembered?.ToJson());
        script.Setup<bool>("save", _ => true).SetResult(true);
        script.Setup<string?>("load", key + ".fertilizers").SetResult(null);
        script.SetupVoid("clear", _ => true).SetVoidResult();
        script.SetupVoid("address", _ => true).SetVoidResult();
        script.SetupModule("watch", _ => true).SetupVoid("stop").SetVoidResult();
        return script;
    }

    private static string[] Addresses(BunitJSModuleInterop script) =>
        [.. script.Invocations["address"].Select(call => (string)call.Arguments[0]!)];

    private static void InCulture(string name, Action action)
    {
        (CultureInfo culture, CultureInfo ui) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(name);
            action();
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, ui);
        }
    }

    private sealed class SlowBrowser(Task<IJSObjectReference> script) : IJSRuntime
    {
        public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => (TValue)await script;

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            InvokeAsync<TValue>(identifier, args);
    }

    // ---------------------------------------------------------------- one page, two calculators

    /// <summary>
    /// Two calculators on one page are two: a volume, a salt and a language chosen in the first stay there.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TwoOnAPage_DoNotAffectEachOther()
    {
        IRenderedComponent<NpkCalculator> first = Render<NpkCalculator>(p => p.Add(c => c.Language, "en"));
        IRenderedComponent<NpkCalculator> second = Render<NpkCalculator>(p => p.Add(c => c.Language, "en"));
        string before = Plain(second.Markup);

        Field(first, "liters").Change("37");
        Field(first, "t-N").Change("111");
        first.FindAll(".npk-salt-row input")[0].Change(true);
        first.Render(p => p.Add(c => c.Language, "ru"));

        first.Markup.Should().Contain("Рецепт на 37").And.NotContain("Recipe for");

        // The figure it already has, typed again: enough for it to work everything out and draw it anew.
        Field(second, "liters").Change("100");
        Plain(second.Markup).Should().Be(before);
    }

    /// <summary>
    /// Every id on the page is there once and every label finds its own field. With an id twice, a click on a label
    /// of the second calculator puts the cursor in the first.
    /// </summary>
    [Theory]
    [InlineData("wm=Osmosis")]
    [InlineData("wm=Analysis")]
    [InlineData("ae=1" + HardWater)]
    [Trait("Category", "Unit")]
    public void TwoOnAPage_ShareNoIds(string setup)
    {
        IRenderedComponent<IComponent> page = Render(builder =>
        {
            foreach (int at in new[] { 0, 10 })
            {
                builder.OpenComponent<NpkCalculator>(at);
                builder.AddComponentParameter(at + 1, nameof(NpkCalculator.InitialState), State("t=N%3D150%20L%3D100&" + setup));
                builder.CloseComponent();
            }
        });
        OpenSaltForms(page);

        string[] ids = [.. page.FindAll("[id]").Select(e => e.Id!)];
        string?[] labels = [.. page.FindAll("label[for]").Select(e => e.GetAttribute("for"))];

        ids.Should().OnlyHaveUniqueItems().And.HaveCountGreaterThan(40);
        labels.Should().BeEquivalentTo(page.FindAll("input[id], select[id]").Select(e => e.Id));
    }

    // The form for a fertilizer of one's own, as a liquid, which has the most fields.
    private static void OpenSaltForms(IRenderedComponent<IComponent> page)
    {
        for (int i = 0; i < page.FindAll(".npk-salt-list").Count; i++)
        {
            page.FindAll(".npk-salt-list")[i].ParentElement!.QuerySelectorAll(".npk-button-row button")[2].Click();
        }

        for (int i = 0; i < page.FindAll(".npk-fertilizer-form").Count; i++)
        {
            page.FindAll(".npk-fertilizer-form")[i].QuerySelectorAll(".npk-segmented button")[1].Click();
        }
    }

    // ---------------------------------------------------------------- the application's culture

    /// <summary>
    /// In an application that writes a decimal comma the calculator is the same to the last character. A comma in a
    /// number field shows as an empty field, and one in a weight is another way to misread it.
    /// </summary>
    /// <param name="culture">German has a decimal comma. Swedish has that and a minus of its own.</param>
    /// <param name="setup">The water, which decides the fields there are.</param>
    [Theory]
    [InlineData("de-DE", "wm=Osmosis")]
    [InlineData("de-DE", "wm=Analysis&w=Ca:40.5,Fe:0.02")]
    [InlineData("de-DE", "ae=1&ay=Nitric60" + HardWater)]
    [InlineData("sv-SE", "ae=1&ay=Nitric60" + HardWater)]
    [Trait("Category", "Unit")]
    public void InAnApplicationWithADecimalComma_EveryNumberHasADot(string culture, string setup)
    {
        string Page()
        {
            IRenderedComponent<IComponent> page = Render<NpkCalculator>(p => p
                .Add(c => c.Language, "en")
                .Add(c => c.InitialState, new CalculatorModel
                {
                    TargetText = "N=150.5 P=50 K=210 Ca=160 Mg=50 Fe=1.4 Cu=0.05 L=12.5",
                }.With(State(setup + "&c=0.5"))));

            // The formula fills in the figures, and there is the molar mass, the breakdown and the preview besides.
            OpenSaltForms(page);
            Field(page, "f-name").Input("Bag");
            Field(page, "f-formula").Change("Ca(NO3)2*4H2O");
            Field(page, "f-solubility").Input("12.5");
            Field(page, "f-density").Input("1.3");
            page.Markup.Should().Contain("ppm: N 118.6, Ca 169.7");

            string[] numbers =
            [
                .. page.FindAll("input[type=number][value]").Concat(page.FindAll("input[inputmode=decimal]"))
                    .Select(e => e.GetAttribute("value")!).Where(value => value.Length > 0),
            ];
            numbers.Should().Contain(["12.5", "150.5", "0.05", "0.5", "11.863"]).And.OnlyContain(n => NumberInHtml().IsMatch(n));
            return Plain(page.Markup);
        }

        string plain = string.Empty, foreign = string.Empty;
        InCulture("", () => plain = Page());
        InCulture(culture, () => foreign = Page());

        foreign.Should().Be(plain);
    }

    // ---------------------------------------------------------------- the page's address and the browser's storage

    /// <summary>
    /// Unless it is asked to, the calculator touches neither the address nor local storage, and offers no button for
    /// what it does not do. It runs without a line of JavaScript.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ByDefault_NothingIsStoredAndTheAddressIsLeftAlone()
    {
        BunitNavigationManager navigation = Services.GetRequiredService<BunitNavigationManager>();
        navigation.NavigateTo("/tools/npk#v=3&t=N%3D99%20L%3D42&s=potassium-nitrate&n=1");
        string address = navigation.Uri;

        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p.Add(c => c.Language, "en"));
        Field(page, "liters").Change("37");

        JSInterop.Invocations.Should().BeEmpty();
        navigation.Uri.Should().Be(address);
        page.Markup.Should().Contain("Recipe for 37 L");
        page.FindAll(".npk-button-row button, .npk-button-row a").Select(b => b.TextContent.Trim())
            .Should().Contain(["Download", "Open"]).And.NotContain(["Link", "Forget"]);
        page.Markup.Should().NotContain("This browser remembers").And.NotContain("Everything stays on this device");
    }

    /// <summary>
    /// With the setup in the address only what comes after the <c>#</c> changes. The path used to be replaced by the
    /// root of the application, so a reload opened another page of the host's.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void SyncUrl_KeepsThePathOfThePage()
    {
        BunitNavigationManager navigation = Services.GetRequiredService<BunitNavigationManager>();
        navigation.NavigateTo("/tools/npk?plan=7#v=3&t=N%3D99%20L%3D42&s=potassium-nitrate&n=1");
        string opened = navigation.Uri;
        BunitJSModuleInterop script = Browser();

        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p.Add(c => c.SyncUrl, true));
        Field(page, "liters").GetAttribute("value").Should().Be("42", because: "the link is opened");
        Field(page, "liters").Change("37");

        Addresses(script).Should().HaveCount(2).And.OnlyContain(a => a.StartsWith("http://localhost/tools/npk?plan=7#v=3&t="));
        Addresses(script)[^1].Should().Contain("L%3D37");
        navigation.Uri.Should().Be(opened, because: "the page's router and its guards are not involved");
        script.VerifyNotInvoke("load");
        script.VerifyNotInvoke("save");
    }

    /// <summary>
    /// A link pasted into the open page is opened. An address with another path is the reader leaving, and means
    /// nothing to the calculator.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void SyncUrl_OpensALinkToThisPageOnly()
    {
        BunitNavigationManager navigation = Services.GetRequiredService<BunitNavigationManager>();
        navigation.NavigateTo("/tools/npk");
        Browser();
        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p.Add(c => c.SyncUrl, true));

        navigation.NavigateTo("/tools/npk#v=3&t=N%3D99%20L%3D42&s=potassium-nitrate&n=1");
        page.WaitForAssertion(() => Field(page, "liters").GetAttribute("value").Should().Be("42"));

        navigation.NavigateTo("/elsewhere#v=3&t=N%3D99%20L%3D55&s=potassium-nitrate&n=1");
        Field(page, "liters").GetAttribute("value").Should().Be("42");
    }

    /// <summary>
    /// Where only the calculator is interactive Blazor says nothing about a pasted link, so the browser is asked. The
    /// listener goes when the calculator does.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task SyncUrl_HearsOfALinkFromTheBrowserToo()
    {
        BunitJSModuleInterop script = Browser();
        BunitJSModuleInterop listener = script.SetupModule("watch", _ => true);
        listener.SetupVoid("stop").SetVoidResult();
        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p.Add(c => c.SyncUrl, true));
        DotNetObjectReference<StoragePanel> panel = (DotNetObjectReference<StoragePanel>)script.VerifyInvoke("watch").Arguments[0]!;

        await page.InvokeAsync(() => panel.Value.OpenAddress("http://localhost/#v=3&t=N%3D99%20L%3D42&s=potassium-nitrate&n=1"));
        Field(page, "liters").GetAttribute("value").Should().Be("42");

        await DisposeComponentsAsync();
        listener.VerifyInvoke("stop");
    }

    /// <summary>
    /// The script arrives after the reader has gone to another page. That page's address is not to be written on.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task SyncUrl_AfterTheReaderHasLeft_WritesNothing()
    {
        TaskCompletionSource<IJSObjectReference> download = new();
        IJSObjectReference script = Substitute.For<IJSObjectReference>();
        await using BunitContext slow = new();
        slow.Services.AddSingleton<IJSRuntime>(new SlowBrowser(download.Task));
        slow.SetRendererInfo(new RendererInfo("Server", true));
        slow.Render<NpkCalculator>(p => p.Add(c => c.SyncUrl, true).Add(c => c.StorageKey, "mine"));

        await slow.DisposeComponentsAsync();
        await slow.Renderer.Dispatcher.InvokeAsync(() => download.SetResult(script));

        script.ReceivedCalls().Select(call => call.GetMethodInfo().Name).Should().Equal(nameof(IAsyncDisposable.DisposeAsync));
    }

    /// <summary>The setup is kept under the key the page gave, and nowhere else, and comes back from there.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void StorageKey_KeepsTheSetupUnderThatKey()
    {
        BunitJSModuleInterop script = Browser("mine", State("t=N%3D99%20L%3D42"));

        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p.Add(c => c.StorageKey, "mine"));
        Field(page, "liters").GetAttribute("value").Should().Be("42");
        Field(page, "liters").Change("37");

        JSRuntimeInvocation[] saves = [.. script.Invocations["save"]];
        saves.Should().HaveCount(2).And.OnlyContain(call => (string)call.Arguments[0]! == "mine");
        CalculatorState.FromJson((string)saves[^1].Arguments[1]!)!.Target.Should().Be("N=99 L=37");
        script.VerifyNotInvoke("address");
    }

    /// <summary>
    /// A key that turns up later is not used: the setup under it was never opened, so the next edit would overwrite it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void StorageKey_GivenLater_OverwritesNothing()
    {
        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>();

        page.Render(p => p.Add(c => c.StorageKey, "mine"));
        Field(page, "liters").Change("37");

        JSInterop.Invocations.Should().BeEmpty();
    }

    /// <summary>
    /// On a server the setup under the key takes a while to arrive. An edit made before it does is not written over it,
    /// and stays if there turns out to be nothing.
    /// </summary>
    /// <param name="remembered">What the browser has under the key.</param>
    /// <param name="kept">What the page shows and the browser has in the end.</param>
    [Theory]
    [InlineData("N=99 L=42", "42")]
    [InlineData(null, "37")]
    [Trait("Category", "Unit")]
    public void StorageKey_AnEditBeforeTheDraftIsRead_DoesNotReplaceIt(string? remembered, string kept)
    {
        BunitJSModuleInterop script = Browser();
        JSRuntimeInvocationHandler<string?> draft = script.Setup<string?>("load", "mine");
        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p.Add(c => c.StorageKey, "mine").Add(c => c.SyncUrl, true));

        Field(page, "liters").Change("37");
        script.VerifyInvoke("load");
        script.VerifyNotInvoke("save");
        script.VerifyNotInvoke("address");

        draft.SetResult(remembered is null ? null : State("t=" + Uri.EscapeDataString(remembered)).ToJson());
        page.WaitForAssertion(() => script.VerifyInvoke("save"));
        Field(page, "liters").GetAttribute("value").Should().Be(kept);
        CalculatorState.FromJson((string)script.VerifyInvoke("save").Arguments[1]!)!.Target.Should().EndWith("L=" + kept);
    }

    /// <summary>
    /// A shared link is shown and not saved, "Back to mine" brings the reader's own setup, and "Forget" does not write
    /// it straight back.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void StorageKeyAndSyncUrl_ALinkLeavesTheDraftAlone()
    {
        Services.GetRequiredService<BunitNavigationManager>()
            .NavigateTo("/tools/npk#v=3&t=N%3D99%20L%3D42&s=potassium-nitrate&n=1");
        BunitJSModuleInterop script = Browser("mine", State("t=N%3D150%20L%3D70"));
        List<CalculatorState> told = [];

        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p
            .Add(c => c.Language, "en").Add(c => c.StorageKey, "mine").Add(c => c.SyncUrl, true).Add(c => c.StateChanged, told.Add));

        Field(page, "liters").GetAttribute("value").Should().Be("42");
        page.FindAll(".npk-shared-link").Should().HaveCount(1);
        script.VerifyNotInvoke("save");
        told.Should().BeEmpty(because: "following a link is not an edit, and a page that saves would lose its own");

        page.FindAll(".npk-shared-link button")[1].Click();
        Field(page, "liters").GetAttribute("value").Should().Be("70");
        page.FindAll(".npk-shared-link").Should().BeEmpty();
        told.Should().ContainSingle().Which.Target.Should().Be("N=150 L=70");
        int saved = script.Invocations["save"].Count;

        page.FindAll(".npk-button-row button").Single(b => b.TextContent == "Forget").Click();
        script.Invocations["clear"].Select(call => call.Arguments[0]).Should().Equal("mine", "mine.backup");
        script.Invocations["save"].Should().HaveCount(saved);
        told.Should().ContainSingle();
    }

    // ---------------------------------------------------------------- what the page is told

    /// <summary>
    /// The page hears of the first recipe and of every one after an edit, and is told when there is none: it would
    /// otherwise go on showing the weights for another target.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void RecipeChanged_GivesTheRecipeOnThePageOrNothing()
    {
        List<Recipe?> told = [];
        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p.Add(c => c.RecipeChanged, told.Add));

        told.Should().ContainSingle().Which!.Mix.WaterLiters.Should().Be(100);

        Field(page, "liters").Change("37");
        told.Should().HaveCount(2);
        told[1]!.Mix.WaterLiters.Should().Be(37);

        Field(page, "liters").Change("");
        told.Should().HaveCount(3);
        told[2].Should().BeNull();
    }

    /// <summary>
    /// The page hears of every edit, with all of the setup, and that setup given back opens the same calculator.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void StateChanged_GivesWhatInitialStateTakes()
    {
        List<CalculatorState> told = [];
        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p.Add(c => c.StateChanged, told.Add));
        told.Should().BeEmpty(because: "nobody has changed anything");

        Field(page, "liters").Change("37");
        Field(page, "t-N").Change("111");
        page.FindAll(".npk-salt-row input")[0].Change(true);
        told.Should().HaveCount(3);

        IRenderedComponent<NpkCalculator> again = Render<NpkCalculator>(p => p.Add(c => c.InitialState, told[^1]));
        Plain(again.Markup).Should().Be(Plain(page.Markup));
    }

    /// <summary>
    /// A page that takes its time over what it is told, to write it to a database say, holds up neither the language of
    /// the calculator nor the saving of an edit, and one of its handlers does not wait for the other.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ASlowPage_HoldsNothingUp()
    {
        TaskCompletionSource never = new();
        bool slow = false;
        List<Recipe?> recipes = [];
        List<CalculatorState> states = [];
        BunitJSModuleInterop script = Browser();

        IRenderedComponent<NpkCalculator> atOnce = Render<NpkCalculator>(p => p
            .Add(c => c.Language, "de").Add(c => c.RecipeChanged, (Recipe? _) => never.Task));
        atOnce.Find(".npk").GetAttribute("lang").Should().Be("de");

        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p
            .Add(c => c.StorageKey, "mine")
            .Add(c => c.SyncUrl, true)
            .Add(c => c.RecipeChanged, (Recipe? recipe) => { recipes.Add(recipe); return slow ? never.Task : Task.CompletedTask; })
            .Add(c => c.StateChanged, (CalculatorState state) => { states.Add(state); return never.Task; }));
        slow = true;
        Field(page, "liters").Change("37");

        CalculatorState.FromJson((string)script.Invocations["save"][^1].Arguments[1]!)!.Target.Should().EndWith("L=37");
        Addresses(script)[^1].Should().Contain("L%3D37");
        states.Should().ContainSingle().Which.Target.Should().EndWith("L=37");
        recipes[^1]!.Mix.WaterLiters.Should().Be(37);
    }

    /// <summary>
    /// The setup is what to open with. Given again, as every redraw of the page does, it does not undo an edit.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void InitialState_IsReadOnce()
    {
        CalculatorState saved = State("t=N%3D99%20L%3D42");
        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p.Add(c => c.InitialState, saved));
        Field(page, "liters").GetAttribute("value").Should().Be("42");

        Field(page, "liters").Change("37");
        page.Render(p => p.Add(c => c.InitialState, saved));

        Field(page, "liters").GetAttribute("value").Should().Be("37");
    }

    // ---------------------------------------------------------------- language, parts and looks

    /// <summary>
    /// The language the page asks for, or else the one it is rendered in, or else English. The application keeps its own.
    /// </summary>
    /// <param name="culture">The language of the page.</param>
    /// <param name="asked">What the page asks for.</param>
    /// <param name="shown">What the calculator speaks.</param>
    [Theory]
    [InlineData("de-DE", null, "de")]
    [InlineData("de-DE", "ru", "ru")]
    [InlineData("de-DE", "es-419", "es")]
    [InlineData("ja-JP", null, "en")]
    [InlineData("", null, "en")]
    [Trait("Category", "Unit")]
    public void Language_IsTheOneAskedForOrThePages(string culture, string? asked, string shown) => InCulture(culture, () =>
    {
        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p.Add(c => c.Language, asked));

        Translations t = new();
        t.Use(Language.All.Single(l => l.Tag == shown));
        page.Find(".npk").GetAttribute("lang").Should().Be(shown);
        Titles(page).Should().StartWith(t["target.title"]);
        CultureInfo.CurrentUICulture.Name.Should().Be(culture);
        CultureInfo.CurrentCulture.Name.Should().Be(culture);
    });

    /// <summary>A language changed later reaches every panel, and leaves what was typed where it is.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Language_ChangedLater_RedrawsEveryPanel()
    {
        CalculatorState hard = State("ae=1&ay=Nitric60" + HardWater);
        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p.Add(c => c.Language, "en").Add(c => c.InitialState, hard));
        IRenderedComponent<NpkCalculator> german = Render<NpkCalculator>(p => p.Add(c => c.Language, "de").Add(c => c.InitialState, hard));
        Field(page, "liters").Change("37");
        Field(german, "liters").Change("37");

        page.Render(p => p.Add(c => c.Language, "de"));

        Plain(page.Markup).Should().Be(Plain(german.Markup));
    }

    /// <summary>A part left out is not on the page, and leaving it out changes no weight.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Sections_LeaveOutWhatThePageDoesNotWant()
    {
        IRenderedComponent<NpkCalculator> all = Render<NpkCalculator>(p => p.Add(c => c.Language, "en"));
        IRenderedComponent<NpkCalculator> bare = Render<NpkCalculator>(p => p
            .Add(c => c.Language, "en").Add(c => c.Sections, CalculatorSections.None).Add(c => c.Class, "wide"));

        Titles(all).Should().Contain("Source water").And.Contain("Concentrate");
        Titles(bare).Should().Be(Titles(all).Replace("Source water|", "").Replace("Concentrate|", ""));
        all.Find(".npk-recipe").TextContent.Should().Contain("Concentrate");
        bare.Find(".npk-recipe").TextContent.Should().NotContain("Concentrate");
        bare.Find(".npk-weigh").InnerHtml.Should().Be(all.Find(".npk-weigh").InnerHtml);
        bare.FindAll(".npk.wide").Should().HaveCount(1);
    }

    /// <summary>
    /// Water and acid that are in use are shown even where the page left them out: they are in the recipe, and nobody
    /// could tell why it says what it says.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Sections_DoNotHideWaterOrAcidThatIsInTheRecipe()
    {
        IRenderedComponent<NpkCalculator> page = Render<NpkCalculator>(p => p
            .Add(c => c.Language, "en")
            .Add(c => c.Sections, CalculatorSections.None)
            .Add(c => c.InitialState, State("ae=1&ay=Nitric60" + HardWater)));

        Titles(page).Should().Contain("Source water|Acidification");
    }

    /// <summary>
    /// The language somebody chose last time is the one the list shows. The page used to come back in Russian with
    /// "English" in the list.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void LanguagePicker_ShowsTheRememberedLanguage()
    {
        JSInterop.SetupModule(Script).Setup<string?>("language").SetResult("ru");
        Translations t = new();

        IRenderedComponent<LanguagePicker> picker = Render<LanguagePicker>(p => p.AddCascadingValue(t));

        t.Current.Tag.Should().Be("ru");
        picker.Find("select").GetAttribute("value").Should().Be("ru");
    }
}

/// <summary>Puts a target and the water of another setup together.</summary>
file static class Setups
{
    public static CalculatorState With(this CalculatorModel model, CalculatorState water)
    {
        CalculatorState state = model.Capture();
        (state.Water, state.WaterMode, state.WaterPresetId, state.WaterEc) = (water.Water, water.WaterMode, water.WaterPresetId, water.WaterEc);
        (state.WaterGh, state.WaterKh, state.WaterPh, state.TargetPh) = (water.WaterGh, water.WaterKh, water.WaterPh, water.TargetPh);
        (state.AcidEnabled, state.AcidId, state.ConcentrateLiters) = (water.AcidEnabled, water.AcidId, water.ConcentrateLiters);
        return state;
    }
}
