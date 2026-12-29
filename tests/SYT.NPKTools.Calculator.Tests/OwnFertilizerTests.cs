using AwesomeAssertions;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Catalog;
using SYT.NPKTools.Fertilizers;
using Xunit;
using static SYT.NPKTools.Calculator.Tests.OwnBags;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers a grower's own fertilizers on the shelf: putting them there, changing them, taking them off, and the recipes
/// they take part in.
/// </summary>
public class OwnFertilizerTests
{
    // Six ordinary bags as a European label has them.
    private static readonly (string Name, (string Nutrient, double Percent)[] Oxides)[] EuropeanBags =
    [
        ("Calcium nitrate", [("N-NO3", 14.4), ("N-NH4", 1.1), ("Ca", 26.5)]),
        ("Potassium nitrate", [("N-NO3", 13.5), ("K", 46)]),
        ("MKP", [("P", 52), ("K", 34)]),
        ("Epsom salt", [("Mg", 16), ("S", 32)]),
        ("Potassium sulfate", [("K", 50), ("S", 45)]),
        ("Magnesium nitrate", [("N-NO3", 11), ("Mg", 15)]),
    ];

    private static CalculatorModel With(Func<string, double, LabelLine> line)
    {
        CalculatorModel model = new() { TargetText = "N=150 P=50 K=210 Ca=160 Mg=50 L=100" };
        model.Selected.Clear();
        foreach ((string name, (string Nutrient, double Percent)[] figures) in EuropeanBags)
        {
            model.Keep(Bag(name + ", mine", [.. figures.Select(figure => line(figure.Nutrient, figure.Percent))]));
        }

        model.Recalculate();
        return model;
    }

    /// <summary>
    /// A bag typed in as it is printed, in oxides, weighs out to the same grams as the same bag in elements. The elements
    /// here are worked out with the atomic masses, not by the code under test.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_ForBagsInOxides_GivesTheGramsOfTheSameBagsInElements()
    {
        Dictionary<string, double> shares = new()
        {
            ["P"] = 2 * 30.973762 / ((2 * 30.973762) + (5 * 15.999)),
            ["K"] = 2 * 39.0983 / ((2 * 39.0983) + 15.999),
            ["Ca"] = 40.078 / (40.078 + 15.999),
            ["Mg"] = 24.305 / (24.305 + 15.999),
            ["S"] = 32.06 / (32.06 + (3 * 15.999)),
        };
        CalculatorModel oxides = With((nutrient, percent) =>
            new(nutrient, shares.ContainsKey(nutrient) ? LabelBasis.Oxide : LabelBasis.Element, percent));
        CalculatorModel elements = With((nutrient, percent) =>
            new(nutrient, LabelBasis.Element, percent * shares.GetValueOrDefault(nutrient, 1)));

        static (string, double)[] Grams(CalculatorModel model) =>
            [.. model.Recipes[0].Mix.Select(salt => (salt.Name.Value, Math.Round(salt.Weight.Value, 1))).Order()];

        oxides.Recipes.Should().NotBeEmpty(because: oxides.Error);
        Grams(oxides).Should().HaveCountGreaterThan(3).And.Equal(Grams(elements));
    }

    /// <summary>One that is added is on the shelf, ticked.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryKeep_ForANewOne_PutsItOnTheShelfTicked()
    {
        CalculatorModel model = new();
        int before = model.Catalogue.Count;

        model.Keep(Kno3());

        model.Catalogue.Should().HaveCount(before + 1);
        model.Selected.Should().Contain("Shop KNO3");
    }

    /// <summary>
    /// A name already taken is refused. The shelf is keyed by name, so two salts sharing one would
    /// be selected and deselected together and one would silently ride along in every recipe.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryKeep_WithATakenName_IsRefused()
    {
        CalculatorModel model = new();
        model.Keep(Kno3());

        foreach (string taken in new[] { model.BuiltInNames[0], "shop kno3" })
        {
            model.TryKeep(Kno3(taken), null, out FertilizerProblem? problem).Should().BeFalse();
            problem!.Kind.Should().Be(FertilizerProblemKind.NameRepeated);
        }

        model.Own.Should().ContainSingle();
    }

    /// <summary>What cannot be used never reaches the shelf.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryKeep_ForSomethingUnusable_IsRefused()
    {
        CalculatorModel model = new();

        model.TryKeep(Bag("Bad", new LabelLine("K", LabelBasis.Element, double.NaN)), null, out FertilizerProblem? problem).Should().BeFalse();

        problem!.Kind.Should().Be(FertilizerProblemKind.PercentOutOfRange);
        model.Own.Should().BeEmpty();
    }

    /// <summary>
    /// A new name, density or tank leave the id as it is, so links to the bag still mean it. With another composition it is
    /// another fertilizer, as the format of the file has it, and gets another id. The tick stays with the bag either way.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryKeep_ForANewVersion_KeepsTheIdForTheSameLabelOnly()
    {
        CalculatorModel model = new();
        FertilizerDefinition first = model.Keep(Kno3());
        FertilizerDefinition second = model.Keep(Kcl());
        model.Selected.Remove("Shop KNO3");

        FertilizerDefinition renamed = model.Keep(first with { Name = "Krista K", SolubilityGPerL = 316 }, first.Id);
        renamed.Id.Should().Be(first.Id);
        model.Own.Should().Equal(renamed, second);
        model.Selected.Should().NotContain(["Shop KNO3", "Krista K"]);

        model.Selected.Add("Krista K");
        FertilizerDefinition changed = model.Keep(
            renamed with { Name = "Krista", Label = [new("N-NO3", LabelBasis.Element, 13.5), new("K", LabelBasis.Oxide, 46)] }, renamed.Id);
        changed.Id.Should().NotBe(first.Id);
        model.Own.Should().Equal(changed, second);
        model.Selected.Should().Contain("Krista").And.NotContain("Krista K");
    }

    /// <summary>One more than a file can hold is refused, or the whole list could not be saved.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryKeep_ForMoreThanAFileHolds_IsRefused()
    {
        CalculatorModel model = new();
        model.Import([.. Enumerable.Range(1, FertilizerCatalog.MaxItems).Select(i => Kno3($"Bag {i}") with { Id = $"bag-{i}" })]);

        model.TryKeep(Kcl(), null, out FertilizerProblem? problem).Should().BeFalse();

        problem!.Kind.Should().Be(FertilizerProblemKind.TooManyItems);
        model.Own.Should().HaveCount(FertilizerCatalog.MaxItems);
    }

    /// <summary>
    /// A custom salt stands in for a built-in one. The macro bundle generator only forms a bundle
    /// when all six macronutrients are covered, so the honest test is substitution rather than a
    /// two-salt shelf: drop the catalogue's potassium nitrate, add the grower's own, and the
    /// recipes still come out.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_UsesAnOwnSaltInPlaceOfABuiltInOne()
    {
        CalculatorModel model = new();
        model.Selected.Remove("Potassium Nitrate");
        model.Keep(Kno3());

        model.Recalculate();

        model.Recipes.Should().NotBeEmpty(because: model.Error);
        model.Recipes.SelectMany(r => r.Mix).Select(f => f.Name.Value)
            .Should().Contain("Shop KNO3");
    }

    /// <summary>
    /// Removed, it is off the shelf and out of the recipe. Undone, it is where it was, ticked or not as it was, and what
    /// was ticked in between stays ticked.
    /// </summary>
    /// <param name="ticked">Whether it was ticked.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Category", "Unit")]
    public void Undo_AfterRemove_BringsItBackAsItWas(bool ticked)
    {
        CalculatorModel model = new();
        FertilizerDefinition first = model.Keep(Kno3()), second = model.Keep(Kcl());
        if (!ticked)
        {
            model.Selected.Remove(first.Name);
        }

        model.CanUndo.Should().BeFalse();
        model.Remove(first.Id);

        model.Own.Should().Equal(second);
        model.Catalogue.Should().NotContain(f => f.Name.Value == "Shop KNO3");
        model.Selected.Should().NotContain("Shop KNO3");

        model.Selected.Add("Urea");
        model.CanUndo.Should().BeTrue();
        model.Undo();

        model.Own.Should().Equal(first, second);
        model.Selected.Contains("Shop KNO3").Should().Be(ticked);
        model.Selected.Should().Contain("Urea");
        model.CanUndo.Should().BeFalse();
    }

    /// <summary>
    /// A custom micronutrient salt joins the micro group, decided by composition rather than a flag.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TryKeep_ForAMicroSalt_JoinsTheMicroGroup()
    {
        CalculatorModel model = new();

        model.Keep(Bag("Shop zinc", new("Zn", LabelBasis.Element, 22.7), new("S", LabelBasis.Element, 11.1)));

        Fertilizer added = model.Catalogue.Single(f => f.Name.Value == "Shop zinc");
        FertilizerBundleGenerator.IsMicro(added).Should().BeTrue();
    }

    /// <summary>
    /// Two bags of the same composition under two names used to crash the page. They give a recipe, and the
    /// bag it does not use is named beside the one it does.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Recalculate_WithTwoBagsOfTheSameComposition_GivesARecipe()
    {
        CalculatorModel model = new();
        model.Selected.Remove("Potassium Nitrate");
        model.Keep(Kno3("Bag one"));
        model.Keep(Kno3("Bag two"));

        model.Recalculate();

        RecipeView[] using1 = [.. model.Recipes.Where(r => r.Mix.Any(f => f.Name.Value == "Bag one"))];
        using1.Should().NotBeEmpty(because: model.Error);
        using1.SelectMany(r => r.Mix.Substitutes).Select(f => f.Name.Value).Distinct().Should().Equal("Bag two");
        model.Recipes.SelectMany(r => r.Mix).Select(f => f.Name.Value).Should().NotContain("Bag two");
    }

    // ---------------------------------------------------------------- a file of them

    /// <summary>
    /// A file from another device brings the newer version of a bag there is already, by its id or its name, adds what is
    /// new and says so beforehand. A tick follows its bag, and it can all be undone.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Import_ReplacesTheSameBagAndAddsTheRest()
    {
        CalculatorModel model = new();
        FertilizerDefinition kno3 = model.Keep(Kno3()), kcl = model.Keep(Kcl()), stays = model.Keep(Kno3("Another"));
        model.Selected.Remove(kcl.Name);
        FertilizerDefinition[] file =
        [
            kno3 with { Name = "Krista K" },
            Kcl("SHOP KCL") with { Id = "from-elsewhere", SolubilityGPerL = 340 },
            Kno3("New bag") with { Id = "new-bag" },
            stays,
            FertilizerCatalog.BuiltIn[0],
        ];

        OwnImport preview = model.Preview(file);
        model.Own.Should().Equal([kno3, kcl, stays], because: "nobody has agreed yet");
        preview.Added.Select(own => own.Name).Should().Equal("New bag");
        preview.Replaced.Select(pair => (pair.Mine.Name, pair.InFile.Name)).Should().Equal(("Shop KNO3", "Krista K"), ("Shop KCl", "SHOP KCL"));
        preview.Same.Should().Be(2);
        preview.Problem.Should().BeNull();

        model.Import(file);
        model.Own.Select(own => own.Name).Should().Equal("Krista K", "SHOP KCL", "Another", "New bag");
        model.Selected.Should().Contain(["Krista K", "Another", "New bag"]).And.NotContain(["SHOP KCL", "Shop KNO3"]);

        model.Undo();
        model.Own.Should().Equal(kno3, kcl, stays);
        model.Selected.Should().Contain(["Shop KNO3", "Another"]).And.NotContain(["Shop KCl", "Krista K", "New bag"]);
    }

    /// <summary>
    /// Two bags of a file that have the names or ids of one another here are not lost to each other, and a bag that has the
    /// name of a built-in salt gets a number after it.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Import_WhenNamesAndIdsCross_LosesNothingOfTheFile()
    {
        CalculatorModel model = new();
        FertilizerDefinition one = model.Keep(Kno3("One")), two = model.Keep(Kcl("Two"));

        model.Import([one with { Name = "Two" }, two with { Name = "One" }, Kcl("Urea") with { Id = "x" }]);

        model.Own.Select(own => (own.Name, own.Formula)).Should().BeEquivalentTo([("Two", "KNO3"), ("One", "KCl"), ("Urea (2)", "KCl")]);
    }

    /// <summary>A list that would grow past what a file holds is refused as a whole, and nothing changes.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Import_ForTooMany_ChangesNothing()
    {
        CalculatorModel model = new();
        model.Keep(Kcl());
        FertilizerDefinition[] file = [.. Enumerable.Range(1, FertilizerCatalog.MaxItems).Select(i => Kno3($"Bag {i}") with { Id = $"bag-{i}" })];

        model.Preview(file).Problem!.Kind.Should().Be(FertilizerProblemKind.TooManyItems);
        model.Invoking(m => m.Import(file)).Should().Throw<ArgumentException>();

        model.Own.Should().ContainSingle();
    }
}
