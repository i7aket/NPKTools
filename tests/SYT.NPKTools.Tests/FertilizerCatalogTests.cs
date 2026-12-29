using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using SYT.NPKTools.Catalog;
using SYT.NPKTools.Concentrates;
using SYT.NPKTools.Fertilizers;
using Xunit;
using static SYT.NPKTools.Catalog.FertilizerProblemKind;

namespace SYT.NPKTools.Tests;

/// <summary>
/// Covers the file of fertilizers, <c>docs/fertilizer-format.md</c>: that it comes back as it was, and that a damaged one
/// is refused with a word on why.
/// </summary>
public class FertilizerCatalogTests
{
    /// <summary>The page about the format. Its example is the file these tests start from.</summary>
    private static readonly string Page = ReadPage();

    private static readonly string Example = Page.Split("```json\n")[1].Split("\n```")[0];

    private static string ReadPage()
    {
        using StreamReader reader = new(typeof(FertilizerCatalogTests).Assembly.GetManifestResourceStream("fertilizer-format.md")!);
        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }

    private static FertilizerDefinition Salt(int number, int lines = 1) => new()
    {
        Id = $"salt-{number}",
        Name = $"Salt {number}",
        Label = [.. LabelLine.Nutrients.Take(lines).Select((nutrient, i) => new LabelLine(nutrient, LabelBasis.Element, 0.01 * (i + number + 1)))],
    };

    private static FertilizerProblem Refusal(string json)
    {
        FertilizerFile file = FertilizerCatalog.Read(json);

        file.HasErrors.Should().BeTrue(because: json);
        file.Items.Should().BeEmpty();
        return file.Problems.Should().ContainSingle().Subject;
    }

    // ---------------------------------------------------------------- there and back

    /// <summary>
    /// The example on the page is read without an error, and written it is the same file to the last byte.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ReadAndWrite_TheDocumentedExample_GiveTheSameFile()
    {
        FertilizerFile file = FertilizerCatalog.Read(Example);

        file.Problems.Should().ContainSingle().Which.Should().Be(
            new FertilizerProblem(SolubilityMissing, "Without the solubility a concentrate with it cannot be checked.", Item: 0));
        FertilizerCatalog.Write(file.Items).Should().Be(Example);

        // 18% P2O5 and 38% K2O.
        Fertilizer feed = FertilizerCatalog.ToFertilizers(file.Items).Should().ContainSingle().Subject;
        feed.Phosphorus.Value.Should().BeApproximately(7.86, 0.005);
        feed.Potassium.Value.Should().BeApproximately(31.55, 0.005);
        feed.Iron.FeDtpa.Should().Be(0.4);
        feed.Type.Should().Be(ConcentrateType.B);
    }

    /// <summary>Every field comes back as it was, in any alphabet and with every digit.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ReadAndWrite_KeepEveryField()
    {
        FertilizerDefinition full = new()
        {
            Id = "zhelezo-2",
            Name = "Железо \"6 %\" <жидкое> 液体 🌱",
            Brand = "Крона & Co",
            Country = "UA",
            Kind = FertilizerKind.Liquid,
            DensityKgPerL = 1.3,
            Label = [new("Fe", LabelBasis.Element, 6.000000000000001, "EDDHA"), new("K", LabelBasis.Oxide, 0.1)],
            Formula = "K₂O",
            SolubilityGPerL = 1e-7,
            Tank = ConcentrateType.A,
            Source = "the bag\nand the shop",
            CheckedOn = new DateOnly(2026, 2, 28),
        };

        string json = FertilizerCatalog.Write([full, Salt(1)]);
        FertilizerFile file = FertilizerCatalog.Read(json);

        file.HasErrors.Should().BeFalse();
        file.Items.Should().BeEquivalentTo([full, Salt(1)], options => options.WithStrictOrdering());
        FertilizerCatalog.Write(file.Items).Should().Be(json);
        json.Should().Contain("Крона", because: "somebody may open the file and read it").And.NotContain("\r");
    }

    /// <summary>
    /// The built-in catalogue in this form is the same 39 salts, and survives a file. Nothing on it is an error, and the
    /// warnings are those it should have.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void BuiltIn_IsTheCatalogue()
    {
        IReadOnlyList<Fertilizer> salts = new FertilizerCollectionBuilder().All().Build();

        FertilizerFile file = FertilizerCatalog.Read(FertilizerCatalog.Write(FertilizerCatalog.BuiltIn));
        IReadOnlyList<Fertilizer> back = FertilizerCatalog.ToFertilizers(file.Items);

        back.Should().HaveCount(39).And.Equal(salts, new FertilizerAttributesComparer().Equals);
        back.Select(salt => (salt.CatalogueId, salt.Name, salt.Type)).Should().Equal(salts.Select(salt => (salt.CatalogueId, salt.Name, salt.Type)));

        string[] With(FertilizerProblemKind kind) =>
            [.. file.Problems.Where(problem => problem.Kind == kind).Select(problem => file.Items[problem.Item!.Value].Id)];
        With(HasUrea).Should().BeEquivalentTo("urea", "urea-phosphate");
        With(HighChloride).Should().BeEquivalentTo("potassium-chloride", "ammonium-chloride", "calcium-chloride");
        With(LooksLikeOxide).Should().BeEquivalentTo("phosphoric-acid-100");
        With(FormulaDisagrees).Should().BeEquivalentTo("phosphoric-acid-75", "phosphoric-acid-85");
        file.Problems.Select(problem => problem.Kind).Distinct().Should().BeEquivalentTo(
            [HasUrea, HighChloride, LooksLikeOxide, FormulaDisagrees, SolubilityMissing]);
        file.Items.Where(item => item.Kind == FertilizerKind.Liquid).Select(item => item.DensityKgPerL).Should().Equal(1.579, 1.685);
        file.Items.Single(item => item.Id == "potassium-nitrate").SolubilityGPerL.Should().Be(SolubilityTable.Default.Limit("Potassium Nitrate"));
    }

    /// <summary>
    /// An application may carry definitions in JSON of its own. Blazor does it with the parameters of a component.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ADefinition_SurvivesAnOrdinarySerializer()
    {
        string json = JsonSerializer.Serialize(FertilizerCatalog.BuiltIn, JsonSerializerOptions.Web);

        JsonSerializer.Deserialize<IReadOnlyList<FertilizerDefinition>>(json, JsonSerializerOptions.Web)
            .Should().BeEquivalentTo(FertilizerCatalog.BuiltIn, options => options.WithStrictOrdering());
    }

    // ---------------------------------------------------------------- what is refused

    /// <summary>A file that is something else, or nothing.</summary>
    /// <param name="json">The file.</param>
    /// <param name="kind">What is said about it.</param>
    [Theory]
    [InlineData("", FileUnreadable)]
    [InlineData("  ", FileUnreadable)]
    [InlineData("\ud800", FileUnreadable)]
    [InlineData("""{"\ud800":1}""", FileOfAnotherKind)]
    [InlineData("""{"schema":"\ud800"}""", FileOfAnotherKind)]
    [InlineData("""{"schema":"npktools-fertilizers","version":1,"items":[],"\ud800":1}""", FileUnreadable)]
    [InlineData("null", FileOfAnotherKind)]
    [InlineData("[]", FileOfAnotherKind)]
    [InlineData("42", FileOfAnotherKind)]
    [InlineData("{}", FileOfAnotherKind)]
    [InlineData("<html></html>", FileUnreadable)]
    [InlineData("""{"target":"N=150 L=100","water":{}}""", FileOfAnotherKind)]
    [InlineData("""{"schema":"npktools-recipes","version":1,"items":[]}""", FileOfAnotherKind)]
    [InlineData("""{"schema":1,"version":1,"items":[]}""", FileOfAnotherKind)]
    [InlineData("""{"schema":"npktools-fertilizers"}""", FileUnreadable)]
    [InlineData("""{"schema":"npktools-fertilizers","items":[]}""", FileUnreadable)]
    [InlineData("""{"schema":"npktools-fertilizers","version":0,"items":[]}""", FileUnreadable)]
    [InlineData("""{"schema":"npktools-fertilizers","version":"1","items":[]}""", FileUnreadable)]
    [InlineData("""{"schema":"npktools-fertilizers","version":1.5,"items":[]}""", FileUnreadable)]
    [InlineData("""{"schema":"npktools-fertilizers","version":1,"items":null}""", FileUnreadable)]
    [InlineData("""{"schema":"npktools-fertilizers","version":1,"items":[null]}""", FileUnreadable)]
    [InlineData("""{"schema":"npktools-fertilizers","version":1,"items":{}}""", FileUnreadable)]
    [InlineData("""{"schema":"npktools-fertilizers","version":1,"items":[]} x""", FileUnreadable)]
    [InlineData("""{"schema":"npktools-fertilizers","version":2,"items":[{"grams":1}],"prices":{}}""", FileTooNew)]
    [Trait("Category", "Unit")]
    public void Read_AnotherFile_IsRefusedWithAReason(string json, FertilizerProblemKind kind) =>
        Refusal(json).Kind.Should().Be(kind);

    /// <summary>
    /// One field of the example damaged. Each is refused and the place named, where a tolerant reader would make another
    /// fertilizer of it: a misspelt "chelate" turns a chelate into a plain salt.
    /// </summary>
    /// <param name="was">What the example says.</param>
    /// <param name="is">What it says now.</param>
    /// <param name="place">Where the reader has to point.</param>
    [Theory]
    [InlineData("\"chelate\": \"DTPA\"", "\"chelat\": \"DTPA\"", "$.items[0].label[4]")]
    [InlineData("\"brand\"", "\"Brand\"", "$.items[0]")]
    [InlineData("\"brand\": \"MasterBlend\"", "\"kind\": \"liquid\"", "$.items[0]")]
    [InlineData("\"percent\": 18", "\"percent\": \"18\"", "$.items[0].label[1].percent")]
    [InlineData("\"percent\": 18", "\"percent\": 18,5", "")]
    [InlineData("\"percent\": 18", "\"percent\": null", "$.items[0].label[1].percent")]
    [InlineData("\"percent\": 18", "\"percent\": NaN", "")]
    [InlineData("\"kind\": \"solid\"", "\"kind\": \"powder\"", "$.items[0].kind")]
    [InlineData("\"kind\": \"solid\"", "\"kind\": 1", "$.items[0].kind")]
    [InlineData("\"tank\": \"B\"", "\"tank\": \"C\"", "$.items[0].tank")]
    [InlineData("\"tank\": \"B\"", "\"tank\": 2", "$.items[0].tank")]
    [InlineData("\"kind\": \"solid\"", "\"kind\": \"solid, liquid\"", "$.items[0].kind")]
    [InlineData("\"kind\": \"solid\"", "\"kind\": \"SOLID\"", "$.items[0].kind")]
    [InlineData("\"kind\": \"solid\"", "\"kind\": \" solid\"", "$.items[0].kind")]
    [InlineData("\"kind\": \"solid\"", "\"kind\": \"\"", "$.items[0].kind")]
    [InlineData("\"kind\": \"solid\"", "\"kind\": null", "$.items[0].kind")]
    [InlineData("\"tank\": \"B\"", "\"tank\": \"A, B\"", "$.items[0].tank")]
    [InlineData("\"tank\": \"B\"", "\"tank\": \"b\"", "$.items[0].tank")]
    [InlineData("\"tank\": \"B\"", "\"tank\": \"None\"", "$.items[0].tank")]
    [InlineData("\"as\": \"oxide\"", "\"as\": \"element, oxide\"", "$.items[0].label[1].as")]
    [InlineData("\"as\": \"oxide\"", "\"as\": \"OXIDE\"", "$.items[0].label[1].as")]
    [InlineData("\"as\": \"oxide\"", "\"as\": 1", "$.items[0].label[1].as")]
    [InlineData("\"as\": \"oxide\"", "\"as\": null", "$.items[0].label[1].as")]
    [InlineData("\"checkedOn\": \"2026-12-29\"", "\"checkedOn\": \"29.12.2026\"", "$.items[0].checkedOn")]
    [InlineData("\"name\": \"MasterBlend 4-18-38\"", "\"name\": null", "$.items[0].name")]
    [InlineData("\"name\": \"MasterBlend 4-18-38\"", "\"name\": \"\\ud800\"", "$.items[0].name")]
    [InlineData("\"name\": \"MasterBlend 4-18-38\",", "", "$.items[0]")]
    [InlineData("\"id\": \"masterblend-4-18-38\",", "", "$.items[0]")]
    [Trait("Category", "Unit")]
    public void Read_WithAFieldDamaged_IsRefusedAndSaysWhere(string was, string @is, string place)
    {
        FertilizerProblem problem = Refusal(ReplaceFirst(Example, was, @is));

        problem.Kind.Should().Be(FileUnreadable);
        (problem.Value ?? string.Empty).Should().StartWith(place);
        problem.Message.Should().NotBeEmpty();
    }

    /// <summary>
    /// Without <c>as</c> there is no telling 18% P from 18% P₂O₅, so it is not guessed.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Read_WithoutTheBasis_IsRefused()
    {
        FertilizerProblem problem = Refusal(ReplaceFirst(Example, "\"as\": \"oxide\",", string.Empty));

        problem.Kind.Should().Be(FileUnreadable);
        problem.Value.Should().Be("$.items[0].label[1]");
        problem.Message.Should().Contain("as");
    }

    /// <summary>
    /// A label that is empty where a line should be. The serializer lets it through, and the checks would stop at it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Read_WithNullForALineOfALabel_IsRefused()
    {
        JsonNode file = JsonNode.Parse(Example)!;
        file["items"]![0]!["label"]![0] = null;

        Refusal(file.ToJsonString()).Kind.Should().Be(FileUnreadable);
    }

    private static string ReplaceFirst(string text, string was, string @is)
    {
        int at = text.IndexOf(was, StringComparison.Ordinal);
        at.Should().BeGreaterThan(0);
        return string.Concat(text.AsSpan(0, at), @is, text.AsSpan(at + was.Length));
    }

    /// <summary>
    /// A file cut short anywhere, and one with any single character changed: it is read or refused, and never throws.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Read_ADamagedFile_NeverThrows()
    {
        const string Noise = "\0\"\\{}[],:0-e9 \ud800é";

        for (int at = 0; at < Example.Length; at++)
        {
            FertilizerCatalog.Read(Example[..at]).HasErrors.Should().BeTrue(because: "it ends at {0}", at);
            FertilizerCatalog.Read(Example.Insert(at, "\\ud800"));

            foreach (char wrong in Noise)
            {
                StringBuilder damaged = new(Example) { [at] = wrong };
                FertilizerCatalog.Read(damaged.ToString());
            }
        }
    }

    /// <summary>A number too large for a double is infinite, and infinity is no percentage.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Read_ANumberWithoutEnd_IsAnError() =>
        FertilizerCatalog.Read(ReplaceFirst(Example, "\"percent\": 18", "\"percent\": 1e999")).HasErrors.Should().BeTrue();

    /// <summary>
    /// 200 KB is read and one byte more is not, whatever is in it. The size is in bytes, and a Cyrillic letter has two.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Read_ALargeFile_IsRefusedUnread()
    {
        string full = Example + new string(' ', FertilizerCatalog.MaxBytes - Encoding.UTF8.GetByteCount(Example));

        FertilizerCatalog.Read(full).HasErrors.Should().BeFalse();
        Refusal(full + " ").Kind.Should().Be(FileTooLarge);
        Refusal(new string('[', 10_000_000)).Kind.Should().Be(FileTooLarge);
        Refusal(new string('ж', (FertilizerCatalog.MaxBytes / 2) + 1)).Kind.Should().Be(FileTooLarge);
        Refusal(new string('[', 100_000)).Kind.Should().Be(FileUnreadable, because: "it is too deep and not too large");
    }

    /// <summary>200 fertilizers are read and 201 are refused.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Read_TooManyFertilizers_IsRefused()
    {
        FertilizerDefinition[] most = [.. Enumerable.Range(0, FertilizerCatalog.MaxItems).Select(i => Salt(i))];
        string json = FertilizerCatalog.Write(most);
        JsonNode file = JsonNode.Parse(json)!;
        JsonNode one = JsonNode.Parse(FertilizerCatalog.Write([Salt(200)]))!["items"]![0]!.DeepClone();
        file["items"]!.AsArray().Add(one);

        FertilizerCatalog.Read(json).HasErrors.Should().BeFalse();
        FertilizerFile over = FertilizerCatalog.Read(file.ToJsonString());
        over.HasErrors.Should().BeTrue();
        over.Problems.Should().ContainSingle().Which.Kind.Should().Be(TooManyItems);
    }

    // ---------------------------------------------------------------- the list as a whole

    /// <summary>
    /// The whole file is checked, and each problem says which fertilizer it is about. What is wrong is still there to be
    /// shown.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Read_WithMistakesInSeveral_NamesEachOfThem()
    {
        JsonNode file = JsonNode.Parse(FertilizerCatalog.Write([Salt(0), Salt(20), Salt(40), Salt(60)]))!;
        JsonNode items = file["items"]!;
        items[1]!["name"] = "";
        items[2]!["label"]![0]!["percent"] = 101;
        items[3]!["id"] = "salt-0";

        FertilizerFile read = FertilizerCatalog.Read(file.ToJsonString());

        read.Items.Should().HaveCount(4);
        read.Problems.Where(problem => problem.IsError).Select(problem => (problem.Item, problem.Kind)).Should().Equal(
            (0, IdRepeated), (1, NameMissing), (2, PercentOutOfRange), (3, IdRepeated));
    }

    /// <summary>
    /// Whatever is written can be read, so a list with an error, or one too large for a file, is not written.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void WriteAndToFertilizers_WithAnError_Throw()
    {
        FertilizerDefinition[] twice = [Salt(1), Salt(30) with { Name = "salt 1" }];

        FluentActions.Invoking(() => FertilizerCatalog.Write(twice)).Should().Throw<ArgumentException>().WithMessage("*Salt 1*number 1*already*");
        FluentActions.Invoking(() => FertilizerCatalog.ToFertilizers(twice)).Should().Throw<ArgumentException>();

        FertilizerDefinition[] large = [.. Enumerable.Range(0, FertilizerCatalog.MaxItems).Select(i => Salt(i, lines: 15))];
        FertilizerCatalog.Check(large).Should().NotContain(problem => problem.IsError);
        FluentActions.Invoking(() => FertilizerCatalog.Write(large)).Should().Throw<ArgumentException>().WithMessage("*200 KB*");
    }

    /// <summary>
    /// The page names every problem there is and every value a label can have, so neither can be added without a word there.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void ThePageAboutTheFormat_NamesEverything()
    {
        Enum.GetNames<FertilizerProblemKind>().Should().OnlyContain(kind => Page.Contains($"`{kind}`"));
        LabelLine.Nutrients.Concat(LabelLine.Chelates).Should().OnlyContain(value => Page.Contains($"`{value}`"));
    }
}
