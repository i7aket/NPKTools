using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Blazor.Localisation;
using SYT.NPKTools.Catalog;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers the page of the grower's own fertilizers, with a browser that remembers.
/// </summary>
public sealed partial class NpkFertilizersTests : BunitContext
{
    private const string Key = "mine";
    private const string List = "mine.fertilizers";

    private readonly MemoryBrowser _browser = new();
    private readonly Dictionary<string, string> _places = [];

    public NpkFertilizersTests()
    {
        Services.AddSingleton<IJSRuntime>(_browser);
        SetRendererInfo(new RendererInfo("WebAssembly", true));
    }

    [GeneratedRegex("^(npk-|npk$)")]
    private static partial Regex Ours();

    private IReadOnlyList<FertilizerDefinition> Stored => FertilizerCatalog.Read(_browser.Stored[List]).Items;

    private CalculatorState Draft => CalculatorState.FromJson(_browser.Stored[Key])!;

    // Drawn once before the browser answers, and looked at then: see Places.
    private IRenderedComponent<NpkFertilizers> Page(string language = "en")
    {
        TaskCompletionSource answer = new();
        _browser.Answers = answer.Task;
        IRenderedComponent<NpkFertilizers> page = Render<NpkFertilizers>(p => p.Add(c => c.StorageKey, Key).Add(c => c.Language, language));
        Places(page);
        page.InvokeAsync(answer.SetResult);
        page.Find("fieldset").HasAttribute("disabled").Should().BeFalse();
        return page;
    }

    private IRenderedComponent<NpkCalculator> Calculator() =>
        Render<NpkCalculator>(p => p.Add(c => c.StorageKey, Key).Add(c => c.Language, "en"));

    private static IElement Field(IRenderedComponent<IComponent> page, string name) => page.Find($"[id$='-{name}']");

    private static IElement Button(IRenderedComponent<IComponent> page, string name) =>
        page.FindAll("button").First(b => (b.GetAttribute("aria-label") ?? b.TextContent.Trim()) == name);

    private static void Press(IRenderedComponent<IComponent> page, string name) => Button(page, name).Click();

    private static string[] Names(IRenderedComponent<IComponent> page) =>
        [.. page.FindAll(".npk-fertilizer-list strong").Select(e => e.TextContent)];

    private static IElement Tick(IRenderedComponent<IComponent> page, string name) =>
        page.Find($".npk-fertilizer-list input[aria-label='I have it: {name}']");

    // Where the cursor was put: the id of the field, or what the button says.
    private string Cursor(IRenderedComponent<IComponent> page)
    {
        Places(page);
        return _places[_browser.Focused!];
    }

    // Focusing goes by a reference that Blazor gives an element. bUnit only shows it until the next redraw.
    private void Places(IRenderedComponent<IComponent> page)
    {
        foreach (IElement element in page.FindAll("a, button, input, h2"))
        {
            string? reference = element.Attributes
                .FirstOrDefault(a => a.Name.EndsWith("elementreference", StringComparison.OrdinalIgnoreCase))?.Value;
            if (!string.IsNullOrEmpty(reference))
            {
                _places[reference] = element.GetAttribute("id") ?? element.GetAttribute("aria-label") ?? element.TextContent;
            }
        }
    }

    private static void Fill(IRenderedComponent<IComponent> page, string name, params (string Field, string Text)[] figures)
    {
        Field(page, "f-name").Input(name);
        foreach ((string field, string text) in figures)
        {
            Field(page, "f-" + field).Input(text);
        }
    }

    private static void Add(IRenderedComponent<IComponent> page, string name, params (string Field, string Text)[] figures)
    {
        Press(page, "Add fertilizer");
        Fill(page, name, figures);
        page.Find("form").Submit();
    }

    private static void Open(IRenderedComponent<IComponent> page, string json, string name = "bags.json")
    {
        if (page.FindAll("input[type=file]").Count == 0)
        {
            Press(page, "Open file");
        }

        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText(json, name));
    }

    // ---------------------------------------------------------------- add, change, copy, delete

    /// <summary>
    /// A bag typed in as it is printed, with a decimal comma, is on the list with its own figures, ticked, and the
    /// calculator has it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Add_AsOnTheBag_KeepsTheFiguresAndGivesItToTheCalculator()
    {
        IRenderedComponent<NpkFertilizers> page = Page();

        Add(page, "4-18-38", ("N-NO3", "4"), ("P", "18"), ("K", "38"), ("Fe", "0,4"));

        page.FindAll("form").Should().BeEmpty();
        Stored.Should().ContainSingle().Which.Label.Should().Equal(
            new LabelLine("N-NO3", LabelBasis.Element, 4),
            new LabelLine("P", LabelBasis.Oxide, 18),
            new LabelLine("K", LabelBasis.Oxide, 38),
            new LabelLine("Fe", LabelBasis.Element, 0.4));
        Names(page)[0].Should().Be("4-18-38");
        Tick(page, "4-18-38").HasAttribute("checked").Should().BeTrue();
        page.Find(".npk-toast").TextContent.Should().Contain("Saved: 4-18-38");
        Cursor(page).Should().Be("Change: 4-18-38");

        Calculator().FindAll(".npk-salt-row").Single(row => row.TextContent.Contains("4-18-38"))
            .QuerySelector("input")!.HasAttribute("checked").Should().BeTrue();
    }

    /// <summary>
    /// The same bag typed in as oxides and as elements weighs out to the same grams in the calculator.
    /// </summary>
    /// <remarks>By hand: 52% P2O5 × 0.43642 = 22.694% P, 34% K2O × 0.83015 = 28.225% K.</remarks>
    [Fact]
    [Trait("Category", "Unit")]
    public void Add_InOxidesAndInElements_GivesTheSameGrams()
    {
        string Grams(string basis, string phosphorus, string potassium)
        {
            _browser.Stored.Clear();
            CalculatorModel setup = new() { TargetText = "P=50 K=62 L=100" };
            setup.Selected.Clear();
            _browser.Stored[Key] = setup.Capture().ToJson();

            IRenderedComponent<NpkFertilizers> page = Page();
            Press(page, "Add fertilizer");
            Press(page, basis);
            Fill(page, "MKP", ("P", phosphorus), ("K", potassium));
            page.Find("form").Submit();
            return Calculator().Find(".npk-weigh").TextContent;
        }

        string oxides = Grams("P₂O₅, K₂O, CaO", "52", "34");

        oxides.Should().Contain("MKP").And.Contain("22 g");
        Grams("P₂O₅, K₂O, Ca", "52", "34").Should().Be(oxides);
        Grams("P, K, Ca", "22.694", "28.225").Should().Be(oxides);
    }

    /// <summary>
    /// The figures stay as they were typed when somebody corrects what they are figures of.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Basis_ChangesWhatTheFiguresMeanAndNotTheFigures()
    {
        IRenderedComponent<NpkFertilizers> page = Page();
        Press(page, "Add fertilizer");
        Fill(page, "Bag", ("P", "52"), ("Ca", "10"));
        string Gives() => page.Find(".npk-tag p").TextContent.Trim();

        Gives().Should().Be("1 g per litre gives, ppm: P 226.9, Ca 71.5");
        page.Find("label[for$='-f-P']").TextContent.Should().Be("Phosphorus, P₂O₅");

        Press(page, "P₂O₅, K₂O, Ca");
        Gives().Should().Be("1 g per litre gives, ppm: P 226.9, Ca 100");

        Press(page, "P, K, Ca");
        Gives().Should().Be("1 g per litre gives, ppm: P 520, Ca 100");
        Field(page, "f-P").GetAttribute("value").Should().Be("52");
        page.Find("form .npk-warn").TextContent.Should().Contain("this is a lot for a dry salt");
    }

    /// <summary>
    /// A changed bag stays where it was, with everything the form has no field for.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Change_KeepsWhatTheFormDoesNotShow()
    {
        FertilizerDefinition bag = OwnBags.Bag("Krista", new("K", LabelBasis.Oxide, 46.3), new("N-NO3", LabelBasis.Element, 13.7)) with
        {
            Id = "krista-k",
            Brand = "Yara",
            Country = "DE",
            Source = "https://example.com",
            CheckedOn = new(2026, 12, 1),
        };
        FertilizerDefinition other = OwnBags.Kcl() with { Id = "kcl" };
        _browser.Stored[List] = FertilizerCatalog.Write([bag, other]);
        IRenderedComponent<NpkFertilizers> page = Page();

        Press(page, "Change: Krista");
        Field(page, "f-K").GetAttribute("value").Should().Be("46.3");
        Field(page, "f-name").Input("Krista K");
        page.Find("form").Submit();

        Stored.Should().BeEquivalentTo([bag with { Name = "Krista K" }, other], o => o.WithStrictOrdering());

        Press(page, "Change: Krista K");
        Field(page, "f-K").Input("46");
        page.Find("form").Submit();

        Stored[0].Id.Should().NotBe("krista-k", because: "an id is for one composition");
        Stored[0].Source.Should().Be("https://example.com");
        Stored[0].CheckedOn.Should().BeNull(because: "nobody has compared the new figures with the source");
        Stored[1].Name.Should().Be("Shop KCl");
    }

    /// <summary>Two forms of one metal on a label go in and come out as two.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Add_WithTwoChelatesOfOneMetal_KeepsThemApart()
    {
        IRenderedComponent<NpkFertilizers> page = Page();
        Press(page, "Add fertilizer");
        Fill(page, "Iron mix", ("Fe", "3"));
        page.Find("select[aria-label='Iron: chelated with']").Change("DTPA");
        Press(page, "Another chelate");
        page.Find($"#{Cursor(page)}").Input("2");
        page.Find("form").Submit();

        LabelLine[] both = [new("Fe", LabelBasis.Element, 3, "DTPA"), new("Fe", LabelBasis.Element, 2, "EDTA")];
        Stored[0].Label.Should().Equal(both);

        Press(page, "Change: Iron mix");
        page.Find("form").Submit();
        Stored[0].Label.Should().Equal(both);
    }

    /// <summary>
    /// A built-in salt cannot be changed, so it is copied, under a name of its own in the language of the page.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Copy_OfABuiltInSalt_StartsFromItsComposition()
    {
        IRenderedComponent<NpkFertilizers> page = Page("ru");
        FertilizerDefinition original = FertilizerCatalog.BuiltIn.Single(salt => salt.Id == "potassium-nitrate");
        const string name = "Калиевая селитра";

        page.FindAll(".npk-fertilizer-list li").Single(li => li.QuerySelector("strong")!.TextContent == name)
            .QuerySelectorAll("button").Should().ContainSingle(because: "a built-in one can only be copied").Which.Click();
        page.Find("form").Submit();

        Stored.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Name = $"{name} (2)", original.Label });
        Stored[0].Id.Should().NotBe(original.Id);
    }

    /// <summary>
    /// Deleted, a bag is gone from the calculator too. The cursor is on the button that brings it back, and it comes back
    /// where it was, ticked as it was.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Delete_CanBeUndone()
    {
        IRenderedComponent<NpkFertilizers> page = Page();
        Add(page, "One", ("K", "50"));
        Add(page, "Two", ("K", "40"));
        string before = _browser.Stored[Key];

        Press(page, "Delete: One");
        Stored.Select(own => own.Name).Should().Equal("Two");
        Calculator().FindAll(".npk-salt-row").Should().NotContain(row => row.TextContent.Contains("One"));
        page.Find(".npk-toast").TextContent.Should().Contain("Deleted: One");
        Cursor(page).Should().Be("Undo");

        Press(page, "Undo");
        Names(page).Take(2).Should().Equal("One", "Two");
        Stored.Select(own => own.Name).Should().Equal("One", "Two");
        _browser.Stored[Key].Should().Be(before);
        page.Find(".npk-toast").TextContent.Trim().Should().BeEmpty();
        Cursor(page).Should().Be("Add fertilizer");
    }

    /// <summary>What is ticked here is ticked in the calculator, and the rest of the setup stays as it is.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void IHaveIt_ChangesTheTickAndNothingElse()
    {
        CalculatorModel setup = new() { TargetText = "N=99 Cl=0 L=42", ScaleGrams = 0.01, AcidEnabled = true };
        setup.Water["Ca"] = 40;
        _browser.Stored[Key] = setup.Capture().ToJson();
        IRenderedComponent<NpkFertilizers> page = Page();

        Tick(page, "Potassium Nitrate").Change(false);
        Tick(page, "Urea").Change(true);

        CalculatorState expected = setup.Capture();
        expected.Salts = [.. expected.Salts!.Where(id => id != "potassium-nitrate"), "urea"];
        Draft.Should().BeEquivalentTo(expected);
    }

    // ---------------------------------------------------------------- the form

    /// <summary>
    /// Nothing is called a mistake before somebody saves. Then every mistake is named, nothing is stored, and the cursor is
    /// in the first field that has one.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Save_WithMistakes_NamesThemAndGoesToTheFirst()
    {
        IRenderedComponent<NpkFertilizers> page = Page();
        Press(page, "Add fertilizer");
        Cursor(page).Should().EndWith("-f-name");
        Field(page, "f-K").Input("12.3.4");
        page.FindAll("form .npk-error, form [aria-invalid]").Should().BeEmpty();

        page.Find("form").Submit();

        page.FindAll("form [role=alert] .npk-error").Select(e => e.TextContent.Trim())
            .Should().Equal("Enter a name.", "Potassium: enter a number from 0 to 100.");
        page.FindAll("form [aria-invalid=true]").Should().HaveCount(2);
        Cursor(page).Should().EndWith("-f-name");

        Field(page, "f-name").Input("Bag");
        page.Find("form").Submit();
        Cursor(page).Should().EndWith("-f-K");

        Field(page, "f-K").Input("120");
        page.Find("form").Submit();
        page.Find("form [role=alert]").TextContent.Should().Contain("Potassium: enter a number from 0 to 100.");
        _browser.Written.Should().BeEmpty();

        Field(page, "f-K").Input("12");
        page.Find("form").Submit();
        Stored[0].Label.Should().Equal(new LabelLine("K", LabelBasis.Oxide, 12));
    }

    /// <summary>
    /// A name that a built-in salt has on the screen is taken, although the salt goes by another in the calculation.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Save_WithTheTranslatedNameOfABuiltInSalt_IsRefused()
    {
        IRenderedComponent<NpkFertilizers> page = Page("ru");
        string taken = Names(page)[0];
        page.Find(".npk-fertilizers-head button").Click();
        Fill(page, taken.ToUpperInvariant(), ("K", "46"));

        page.Find("form").Submit();

        page.Find("form [role=alert]").TextContent.Should().Contain(taken.ToUpperInvariant());
        _browser.Written.Should().BeEmpty();
    }

    /// <summary>
    /// A formula fills in the figures of a pure salt while nobody has typed any, and never touches figures off a bag. One
    /// that looks like a chelate fills in nothing: its nitrogen feeds no plant.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Formula_FillsInTheFiguresOfAPureSaltOnly()
    {
        IRenderedComponent<NpkFertilizers> page = Page();
        Press(page, "Add fertilizer");
        string? Of(string field) => Field(page, "f-" + field).GetAttribute("value");

        Field(page, "f-formula").Change("NaCl");
        Of("Cl").Should().StartWith("60.6");
        page.Find("form").Submit();
        page.Find("form [role=alert]").TextContent.Trim().Should().Be("Enter a name.", because: "the two do not come to more than 100%");

        Field(page, "f-formula").Change("KH2PO4");
        Of("Cl").Should().BeNullOrEmpty();
        Of("K").Should().StartWith("28.7");
        page.Find("label[for$='-f-K']").TextContent.Should().Be("Potassium, K");

        Field(page, "f-K").Input("28");
        Field(page, "f-formula").Change("KNO3");
        Of("K").Should().Be("28");
        Of("N-NO3").Should().BeNullOrEmpty();

        Press(page, "Cancel");
        Press(page, "Add fertilizer");
        Field(page, "f-formula").Change("C10H12N2O8NaFe*3H2O");
        Of("Fe").Should().BeNullOrEmpty();
        page.Find("form .npk-warn").TextContent.Should().Contain("This looks like a chelate.");
    }

    /// <summary>
    /// A liquid asks for its density and says what goes wrong without one. Back to dry, the density is not kept.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Kind_ALiquidAsksForItsDensity()
    {
        IRenderedComponent<NpkFertilizers> page = Page();
        Press(page, "Add fertilizer");
        Fill(page, "Iron", ("Fe", "6"));
        page.FindAll("[id$='-f-density']").Should().BeEmpty();

        Press(page, "Liquid");
        page.Find("form .npk-warn").TextContent.Should().Contain("millilitres");
        Field(page, "f-density").Input("1,3");
        page.FindAll("form .npk-warn").Should().BeEmpty();
        page.Find("form").Submit();
        Stored[0].DensityKgPerL.Should().Be(1.3);
        page.Find(".npk-fertilizer-about").TextContent.Should().Contain("liquid, 1.3 kg/L");

        Press(page, "Change: Iron");
        Press(page, "Dry");
        page.Find("form").Submit();
        Stored[0].DensityKgPerL.Should().BeNull();
    }

    /// <summary>
    /// A built-in salt says what is in it that matters to a plant. That its figures look like an oxide, or are not those of its
    /// formula, is advice for somebody typing them in: phosphoric acid is sold in water and is given without it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void AWarning_AboutTyping_IsForOnesOwnOnly()
    {
        IRenderedComponent<NpkFertilizers> page = Page();
        string Row(string name) => page.FindAll(".npk-fertilizer-list li").Single(li => li.QuerySelector("strong")!.TextContent == name).TextContent;

        Row("Urea").Should().Contain("urea nitrogen");
        Row("Phosphoric Acid 100%").Should().NotContain("probably gives the oxide");
        Row("Phosphoric Acid 85%").Should().NotContain("different figures");

        Press(page, "Add fertilizer");
        Press(page, "P, K, Ca");
        Fill(page, "Bag", ("P", "52"));
        page.Find("form").Submit();
        Row("Bag").Should().Contain("probably gives the oxide");
    }

    // ---------------------------------------------------------------- finding

    /// <summary>
    /// Search goes by the name, the formula, the brand and what is in the bag, in the language of the page. The symbol of an
    /// element means the element: "se" is in many a name.
    /// </summary>
    [Theory]
    [InlineData("en", "nitrate potassium", "Potassium Nitrate")]
    [InlineData("en", "se", "Sodium Selenate")]
    [InlineData("en", "selenium", "Sodium Selenate")]
    [InlineData("en", "yara", "House mix")]
    [InlineData("en", "nothing like it", null)]
    [Trait("Category", "Unit")]
    public void Search_FindsByNameElementAndBrand(string language, string search, string? found)
    {
        _browser.Stored[List] = FertilizerCatalog.Write(
            [OwnBags.Bag("House mix", new LabelLine("P", LabelBasis.Element, 3)) with { Id = "bag", Brand = "Yara" }]);
        IRenderedComponent<NpkFertilizers> page = Page(language);

        Field(page, "search").Input(search);

        Names(page).Should().Equal(found is null ? [] : [found]);
        page.FindAll(".npk-empty").Should().HaveCount(found is null ? 1 : 0);
        page.Find(".npk-fertilizers-shelf [role=status]").TextContent.Should().Be(found is null ? "Shown: 0" : "Shown: 1");
    }

    /// <summary>The list can be narrowed to one's own and to what one has.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Show_NarrowsTheList()
    {
        IRenderedComponent<NpkFertilizers> page = Page();
        Add(page, "Bag", ("K", "50"));
        Names(page).Should().HaveCount(FertilizerCatalog.BuiltIn.Count + 1);

        Press(page, "Mine");
        Names(page).Should().Equal("Bag");

        Press(page, "I have");
        int have = Names(page).Length;
        have.Should().Be(Draft.Salts!.Count);
        Tick(page, "Bag").Change(false);
        Names(page).Should().HaveCount(have - 1).And.NotContain("Bag");
        Cursor(page).Should().EndWith("-search", because: "its row is gone, and the cursor was in it");
        page.FindAll(".npk-fertilizers-tools button").Select(b => b.GetAttribute("aria-pressed")).Should().Equal("false", "false", "true");
    }

    // ---------------------------------------------------------------- the file

    /// <summary>
    /// The file has all of the grower's own and opens on another device. It says what it will change first, and until
    /// somebody agrees nothing does.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void File_GoesOutAndComesIn()
    {
        IRenderedComponent<NpkFertilizers> page = Page();
        page.FindAll("a.npk-download").Should().BeEmpty(because: "there is nothing of one's own to download");
        Add(page, "Krista", ("K", "46"));
        IElement link = page.Find("a.npk-download");
        link.GetAttribute("download").Should().Be("npktools-fertilizers.json");
        string file = Uri.UnescapeDataString(link.GetAttribute("href")!.Split(',', 2)[1]);
        file.Should().Be(_browser.Stored[List]);

        _browser.Stored.Clear();
        IRenderedComponent<NpkFertilizers> other = Page();
        Add(other, "krista", ("K", "45"));

        Open(other, file);
        other.Find(".npk-import").TextContent.Should().Contain("bags.json")
            .And.Contain("will give way to the version in the file: krista");
        Cursor(other).Should().EndWith("-import");
        Press(other, "Cancel");
        other.FindAll(".npk-import").Should().BeEmpty();
        Stored[0].Label[0].Percent.Should().Be(45);

        Open(other, file);
        Press(other, "Take them over");
        Stored.Should().ContainSingle().Which.Label[0].Percent.Should().Be(46);
        Cursor(other).Should().Be("Undo");

        Press(other, "Undo");
        Stored.Should().ContainSingle().Which.Label[0].Percent.Should().Be(45);

        Open(other, _browser.Stored[List]);
        other.FindAll(".npk-import").Should().BeEmpty();
        other.Find(".npk-toast").TextContent.Should().Contain("Everything in bags.json is on your list already.");
    }

    /// <summary>A file that cannot be used changes nothing, and what is wrong is said in words, with the name of the bag.</summary>
    [Theory]
    [InlineData("not json", "The file is damaged")]
    [InlineData("""{"target":"N=150 L=50"}""", "A saved recipe is opened in the calculator")]
    [InlineData("""{"schema":"npktools-fertilizers","version":99,"items":[]}""", "made by a newer version")]
    [InlineData(
        """{"schema":"npktools-fertilizers","version":1,"items":[{"id":"a","name":"Bag A","label":[{"nutrient":"Ca","as":"element","percent":190}]}]}""",
        "Bag A: Calcium: enter a number from 0 to 100.")]
    [InlineData(null, "200 KB")]
    [Trait("Category", "Unit")]
    public void File_ThatCannotBeUsed_ChangesNothingAndSaysWhy(string? file, string why)
    {
        IRenderedComponent<NpkFertilizers> page = Page();

        Open(page, file ?? new string(' ', FertilizerCatalog.MaxBytes + 1));

        page.Find("[role=alert].npk-error").TextContent.Should().Contain("Nothing was taken from the file.").And.Contain(why);
        page.FindAll(".npk-import").Should().BeEmpty();
        _browser.Written.Should().BeEmpty();
    }

    /// <summary>
    /// Whoever has fertilizers of their own is reminded to download them until they do, and again after the next change. A
    /// tick is not in the file, so it is no reason.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Reminder_StaysUntilTheListIsDownloaded()
    {
        IRenderedComponent<NpkFertilizers> page = Page();
        page.FindAll(".npk-reminder").Should().BeEmpty(because: "there is nothing to lose yet");

        Add(page, "Krista", ("K", "46"));
        page.FindAll(".npk-reminder").Should().ContainSingle();

        page.Find("a.npk-download").Click();
        Tick(page, "Krista").Change(false);
        page.FindAll(".npk-reminder").Should().BeEmpty();
        Page().FindAll(".npk-reminder").Should().BeEmpty(because: "the browser remembers the download");

        Add(page, "Another", ("K", "40"));
        page.FindAll(".npk-reminder").Should().ContainSingle();
    }

    // ---------------------------------------------------------------- moving in, and other tabs

    /// <summary>
    /// The first visit to the calculator after the update moves the old salts to a list of their own. Before anything is
    /// written, what was there is copied as it was.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void MovingIn_ThroughTheCalculator_CopiesTheOldSetupFirst()
    {
        _browser.Stored[Key] = OldSaltsTests.Draft;

        IRenderedComponent<NpkCalculator> page = Calculator();
        Field(page, "liters").Change("100");

        _browser.Written.Take(3).Should().Equal("mine.backup", List, Key);
        _browser.Stored["mine.backup"].Should().Be(OldSaltsTests.Draft);
        Stored.Select(own => own.Name).Should().Equal("Shop KNO3", "Calcinit", "Iron ~11%", "Unused KCl");
        page.Find(".npk-weigh").TextContent.Should().Contain("Calcinit").And.Contain("76.8 g");

        Page().FindAll(".npk-fertilizer-list li").Take(4).Select(li => li.QuerySelector("input")!.HasAttribute("checked"))
            .Should().Equal(true, true, true, false);
    }

    /// <summary>The same when the first page somebody opens is that of the fertilizers. Looking writes nothing.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void MovingIn_ThroughThisPage_CopiesTheOldSetupFirstToo()
    {
        _browser.Stored[Key] = OldSaltsTests.Draft;
        IRenderedComponent<NpkFertilizers> page = Page();
        Names(page).Take(4).Should().Equal("Shop KNO3", "Calcinit", "Iron ~11%", "Unused KCl");
        _browser.Written.Should().BeEmpty();

        Tick(page, "Unused KCl").Change(true);

        _browser.Written.Should().Equal("mine.backup", List, Key);
        _browser.Stored["mine.backup"].Should().Be(OldSaltsTests.Draft);
        Draft.Salts.Should().Contain(Stored.Select(own => own.Id));
    }

    /// <summary>With no room for the copy nothing is written over the old setup, and the page says that it did not save.</summary>
    /// <param name="full">What there is no room for.</param>
    [Theory]
    [InlineData("mine.backup")]
    [InlineData(List)]
    [Trait("Category", "Unit")]
    public void MovingIn_WithoutRoom_LeavesTheOldSetupAsItIs(string full)
    {
        _browser.Stored[Key] = OldSaltsTests.Draft;
        _browser.Refuses = key => key == full;
        IRenderedComponent<NpkFertilizers> page = Page();

        Tick(page, "Unused KCl").Change(true);

        _browser.Stored[Key].Should().Be(OldSaltsTests.Draft);
        page.Find("[role=alert].npk-error").TextContent.Should().Contain("did not save the last change");

        _browser.Refuses = _ => false;
        Tick(page, "Urea").Change(true);
        page.FindAll("[role=alert].npk-error").Should().BeEmpty();
        _browser.Stored["mine.backup"].Should().Be(OldSaltsTests.Draft);
        Stored.Should().HaveCount(4);
    }

    /// <summary>
    /// A tab that was open during the update goes on writing the old format. What it added joins the list, and what the
    /// list has already is not doubled.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void MovingIn_FromAnOldTabLeftOpen_AddsOnlyWhatIsNew()
    {
        _browser.Stored[Key] = OldSaltsTests.Draft;
        IRenderedComponent<NpkFertilizers> page = Page();
        Press(page, "Delete: Unused KCl");
        Add(page, "Newer", ("K", "46"));
        _browser.Stored[Key] = OldSaltsTests.Draft.Replace("\"name\": \"Unused KCl\"", "\"name\": \"Added there\"", StringComparison.Ordinal);

        Tick(Page(), "Urea").Change(true);

        Stored.Select(own => own.Name).Should().Equal("Shop KNO3", "Calcinit", "Iron ~11%", "Newer", "Added there");
    }

    /// <summary>
    /// A list that cannot be read is not written over before it is copied, the bags inside the setup stand in for it, and
    /// its text can be downloaded.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void AnUnreadableList_IsKeptAndSaid()
    {
        Add(Page(), "Krista", ("K", "46"));
        string unreadable = _browser.Stored[List][..^5];
        _browser.Stored[List] = unreadable;
        _browser.Written.Clear();

        IRenderedComponent<NpkFertilizers> page = Page();
        Names(page)[0].Should().Be("Krista");
        IElement notice = page.Find("[role=alert].npk-error");
        notice.TextContent.Should().Contain("could not be read");
        Uri.UnescapeDataString(notice.QuerySelector("a")!.GetAttribute("href")!).Should().EndWith(unreadable);

        Add(page, "Another", ("K", "40"));
        _browser.Written.Should().Equal("mine.fertilizers.backup", List, Key);
        _browser.Stored["mine.fertilizers.backup"].Should().Be(unreadable);
        Stored.Select(own => own.Name).Should().Equal("Krista", "Another");
    }

    /// <summary>A setup that cannot be read used to be written over at once. It is copied too, and the list is still there.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void AnUnreadableSetup_IsKeptAndTheListIsUsed()
    {
        Add(Page(), "Krista", ("K", "46"));
        _browser.Stored[Key] = "{ broken";

        IRenderedComponent<NpkCalculator> page = Calculator();
        Field(page, "liters").Change("50");

        _browser.Stored["mine.backup"].Should().Be("{ broken");
        page.FindAll(".npk-salt-row").Should().Contain(row => row.TextContent.Contains("Krista"));
        Stored.Should().ContainSingle();
    }

    /// <summary>
    /// Two tabs with the same list: what is added in one, deleted in the other or changed in either is all there in the end,
    /// and an edit of something else does not bring back what the other tab has deleted.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TwoTabs_DoNotUndoEachOther()
    {
        IRenderedComponent<NpkFertilizers> one = Page();
        Add(one, "A", ("K", "10"));
        Add(one, "B", ("K", "20"));
        Add(one, "C", ("K", "30"));
        IRenderedComponent<NpkCalculator> two = Calculator();
        IRenderedComponent<NpkFertilizers> three = Page();

        Press(one, "Delete: A");
        Add(one, "D", ("K", "40"));
        Press(one, "Change: B");
        Fill(one, "B, changed");
        one.Find("form").Submit();

        // It knows nothing of that, and changes nothing on the list.
        Field(two, "liters").Change("50");
        Stored.Select(own => own.Name).Should().Equal("B, changed", "C", "D");

        Add(three, "E", ("K", "50"));
        Press(three, "Delete: C");
        Stored.Select(own => own.Name).Should().BeEquivalentTo("B, changed", "D", "E");
    }

    /// <summary>"Forget" is about the setup. The list took longer to type in, and has a page to delete things from.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Forget_KeepsTheList()
    {
        _browser.Stored[Key] = OldSaltsTests.Draft;
        IRenderedComponent<NpkCalculator> page = Calculator();
        Field(page, "liters").Change("50");

        Press(page, "Forget");

        _browser.Stored.Keys.Should().Equal(List);
        page.Markup.Should().Contain("your own fertilizers stay on their list");
        Calculator().FindAll(".npk-salt-row").Should().Contain(row => row.TextContent.Contains("Calcinit"));
    }

    /// <summary>
    /// "Forget" while somebody else's link is open is about the setup too. What is on the screen then is the sender's, and
    /// the next edit must not take that for the whole list.
    /// </summary>
    /// <param name="theirs">Whether the link has a fertilizer of the sender's own in it.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Category", "Unit")]
    public void Forget_OnASharedLink_KeepsTheListThroughTheNextEdit(bool theirs)
    {
        Add(Page(), "Mine", ("K", "46"));
        IRenderedComponent<NpkCalculator> page = CalculatorAt(SomebodyElses(theirs));
        string recipe = page.Find(".npk-weigh").TextContent;

        Press(page, "Forget");

        _browser.Stored.Keys.Should().Equal(List);
        page.FindAll(".npk-shared-link").Should().BeEmpty();
        page.Find(".npk-weigh").TextContent.Should().Be(recipe, because: "one's own come beside it without a tick");

        Field(page, "liters").Change("50");

        Stored.Select(own => own.Name).Should().Equal(theirs ? ["Mine", "Theirs"] : ["Mine"]);
        page.Markup.Should().Contain("Delete: Mine");
    }

    /// <summary>
    /// The first visit after the update can be through somebody else's link, which moves nothing. Then "Forget" does, before
    /// it deletes the only place where the old salts are.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Forget_OnASharedLinkBeforeMovingIn_MovesTheOldSaltsFirst()
    {
        _browser.Stored[Key] = OldSaltsTests.Draft;
        IRenderedComponent<NpkCalculator> page = CalculatorAt(SomebodyElses(theirs: true));
        _browser.Written.Should().BeEmpty();

        Press(page, "Forget");

        string[] old = ["Shop KNO3", "Calcinit", "Iron ~11%", "Unused KCl"];
        _browser.Stored.Keys.Should().Equal(List);
        Stored.Select(own => own.Name).Should().Equal(old);

        Field(page, "liters").Change("50");
        Stored.Select(own => own.Name).Should().Equal([.. old, "Theirs"]);
    }

    /// <summary>With no room for the list nothing is deleted, and the page does not say that it was.</summary>
    /// <param name="shared">Whether somebody else's link is open.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Category", "Unit")]
    public void Forget_WithoutRoomForTheList_ForgetsNothing(bool shared)
    {
        _browser.Stored[Key] = OldSaltsTests.Draft;
        _browser.Refuses = key => key == List;
        IRenderedComponent<NpkCalculator> page = shared ? CalculatorAt(SomebodyElses(theirs: true)) : Calculator();

        Press(page, "Forget");

        _browser.Stored[Key].Should().Be(OldSaltsTests.Draft);
        page.Markup.Should().Contain("Nothing has been forgotten").And.NotContain("will no longer remember");
        page.FindAll(".npk-shared-link").Should().HaveCount(shared ? 1 : 0);

        _browser.Refuses = _ => false;
        Press(page, "Forget");
        _browser.Stored.Keys.Should().Equal(List);
        Stored.Should().HaveCount(4);
        page.Markup.Should().NotContain("Nothing has been forgotten");
    }

    /// <summary>A list that cannot be read is copied before "Forget" writes the bags from the setup in its place.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Forget_WithAnUnreadableList_KeepsACopyOfIt()
    {
        Add(Page(), "Mine", ("K", "46"));
        string unreadable = _browser.Stored[List][..^5];
        _browser.Stored[List] = unreadable;

        Press(CalculatorAt(SomebodyElses(theirs: false)), "Forget");

        _browser.Stored.Should().NotContainKey(Key);
        _browser.Stored["mine.fertilizers.backup"].Should().Be(unreadable);
        Stored.Select(own => own.Name).Should().Equal("Mine");
    }

    /// <summary>Until the browser has answered nobody knows what there is to lose, so "Forget" deletes nothing.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public async Task Forget_BeforeTheSetupIsRead_DeletesNothing()
    {
        _browser.Stored[Key] = OldSaltsTests.Draft;
        TaskCompletionSource script = new(), address = new(), storage = new();
        _browser.Answers = script.Task;
        IRenderedComponent<NpkCalculator> page = CalculatorAt(SomebodyElses(theirs: true));
        _browser.Answers = address.Task;
        await page.InvokeAsync(script.SetResult);
        _browser.Answers = storage.Task;
        await page.InvokeAsync(address.SetResult);

        Task pressed = Button(page, "Forget").ClickAsync(new());
        await page.InvokeAsync(storage.SetResult);
        await pressed;

        _browser.Stored[Key].Should().Be(OldSaltsTests.Draft);
        page.FindAll(".npk-shared-link").Should().ContainSingle();
    }

    private static string SomebodyElses(bool theirs)
    {
        CalculatorModel sender = new() { Liters = 42 };
        if (theirs)
        {
            sender.Keep(OwnBags.Kno3("Theirs"));
        }

        return sender.Capture().ToFragment();
    }

    // ---------------------------------------------------------------- links, recipe files, and the way back

    /// <summary>
    /// Somebody else's link shows their fertilizers and not one's own. Kept, theirs come beside one's own.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ASharedLink_BringsTheirsAndLosesNoneOfMine()
    {
        Add(Page(), "Mine", ("K", "46"));
        CalculatorModel sender = new() { Liters = 42 };
        sender.Keep(OwnBags.Kno3("Theirs"));

        IRenderedComponent<NpkCalculator> page = CalculatorAt(sender.Capture().ToFragment());
        page.Markup.Should().Contain("Theirs").And.NotContain("Delete: Mine");
        Stored.Select(own => own.Name).Should().Equal("Mine");

        Press(page, "Keep this one");

        Field(page, "liters").GetAttribute("value").Should().Be("42");
        page.Markup.Should().Contain("Delete: Theirs").And.Contain("Delete: Mine");
        Stored.Select(own => own.Name).Should().Equal("Mine", "Theirs");
    }

    /// <summary>A recipe opened from a file brings its fertilizers, and one's own stay.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ARecipeFile_LosesNoneOfMine()
    {
        Add(Page(), "Mine", ("K", "46"));
        IRenderedComponent<NpkCalculator> page = Calculator();

        Press(page, "Open");
        Open(page, OldSaltsTests.Draft, "old.json");

        page.Markup.Should().Contain("Loaded old.json.");
        page.Find(".npk-weigh").TextContent.Should().Contain("Calcinit").And.Contain("76.8 g");
        Stored.Select(own => own.Name).Should().Equal("Mine", "Shop KNO3", "Calcinit", "Iron ~11%", "Unused KCl");
    }

    /// <summary>
    /// Back from here goes to the address of the setup as it was before. That is not a link from somebody else, and the
    /// new fertilizers are there.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void BackToTheCalculator_IsNotASharedLink()
    {
        Field(Calculator(), "liters").Change("42");
        string before = Draft.ToFragment();
        Add(Page(), "One", ("K", "46"));
        Add(Page(), "Two", ("K", "45"));

        IRenderedComponent<NpkCalculator> back = CalculatorAt(before);

        back.FindAll(".npk-shared-link").Should().BeEmpty();
        back.Markup.Should().Contain("Delete: One").And.Contain("Delete: Two");
        Field(back, "liters").GetAttribute("value").Should().Be("42");
    }

    /// <summary>In the calculator one's own fertilizer can be added, taken off the shelf and brought back as well.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void InTheCalculator_AddRemoveAndUndo()
    {
        IRenderedComponent<NpkCalculator> page = Calculator();
        Add(page, "Bag", ("K", "46"));
        Stored.Should().ContainSingle();

        Press(page, "Delete: Bag");
        Stored.Should().BeEmpty();
        Cursor(page).Should().Be("Undo");

        Press(page, "Undo");
        Stored.Should().ContainSingle();
        page.Markup.Should().Contain("Delete: Bag").And.NotContain("has been removed");
    }

    private IRenderedComponent<NpkCalculator> CalculatorAt(string fragment)
    {
        Services.GetRequiredService<BunitNavigationManager>().NavigateTo("/#" + fragment);
        return Render<NpkCalculator>(p => p.Add(c => c.StorageKey, Key).Add(c => c.Language, "en").Add(c => c.SyncUrl, true));
    }

    // ---------------------------------------------------------------- the page itself

    /// <summary>
    /// Until the list has been read nothing on the page can be pressed: a fertilizer typed in before that would be lost.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void BeforeTheListIsRead_NothingCanBePressed()
    {
        _browser.Answers = new TaskCompletionSource().Task;

        Render<NpkFertilizers>(p => p.Add(c => c.StorageKey, Key)).Find("fieldset").HasAttribute("disabled").Should().BeTrue();
    }

    /// <summary>
    /// In every language there are words for everything, every button has a name of its own, every field has a label, and
    /// every class is ours.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void InEveryLanguage_EverythingHasAName()
    {
        Add(Page(), "Bag", ("K", "46"));
        foreach (Language language in Language.All)
        {
            IRenderedComponent<NpkFertilizers> page = Page(language.Tag);
            page.Find(".npk-fertilizers-head button").Click();
            page.Find("form").Submit();

            page.Find(".npk").TextContent.Should().NotMatchRegex(@"\b(fertilizers?|salts?|element|target|storage)\.[a-zA-Z]", because: language.Tag);
            page.FindAll("button").Select(b => b.GetAttribute("aria-label") ?? b.TextContent.Trim())
                .Should().OnlyHaveUniqueItems(because: language.Tag);
            page.FindAll("label[for]").Select(l => l.GetAttribute("for"))
                .Should().BeEquivalentTo(page.FindAll("input[id], select[id]").Select(i => i.Id));
            page.FindAll("select:not([id]), input:not([id])").Should().OnlyContain(f => !string.IsNullOrEmpty(f.GetAttribute("aria-label")));
            page.FindAll(".npk, .npk *").SelectMany(e => e.ClassList).Should().OnlyContain(name => Ours().IsMatch(name));
        }
    }
}
