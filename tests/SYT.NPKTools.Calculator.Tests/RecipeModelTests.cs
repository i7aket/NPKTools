using System.Globalization;
using AwesomeAssertions;
using SYT.NPKTools.Blazor;
using SYT.NPKTools.Blazor.Localisation;
using Xunit;

namespace SYT.NPKTools.Calculator.Tests;

/// <summary>
/// Covers what the model adds to the search: the bag worth buying, the scales, and how a quantity is written.
/// </summary>
public class RecipeModelTests
{
    private static CalculatorModel With(string target, params string[] shelf)
    {
        CalculatorModel model = new() { TargetText = target };
        model.Selected.Clear();
        model.Selected.UnionWith(model.Catalogue.Where(salt => shelf.Contains(salt.CatalogueId)).Select(salt => salt.Name.Value));
        model.Recalculate();
        return model;
    }

    /// <summary>
    /// With two elements nothing supplies, either bag leaves the largest miss at 100 %. It is worth buying all the same.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Advice_ForTwoElementsNothingSupplies_StillNamesOneBag()
    {
        CalculatorModel model = With(
            "N=150 P=50 K=210 Ca=160 Mg=50 Fe=2 Mo=0.05 L=100",
            "calcium-nitrate-greenhouse", "potassium-nitrate", "monopotassium-phosphate", "magnesium-sulfate", "potassium-sulfate", "magnesium-nitrate");

        model.Advice!.Salt.CatalogueId.Should().BeOneOf("iron-edta", "sodium-molybdate");
        model.Advice.MakesExact.Should().BeFalse();
    }

    /// <summary>The one bag that completes the shelf is said to do so.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Advice_ForAnElementNothingSupplies_NamesItsSource()
    {
        CalculatorModel model = With(
            "N=150 P=50 K=210 Ca=160 Mg=50 Mo=0.05 L=100",
            "calcium-nitrate-greenhouse", "potassium-nitrate", "monopotassium-phosphate", "magnesium-sulfate", "potassium-sulfate", "magnesium-nitrate");

        model.Advice!.Salt.CatalogueId.Should().Be("sodium-molybdate");
        model.Advice.MakesExact.Should().BeTrue();
    }

    /// <summary>Nothing is advised where no usual salt helps, such as an element none of them carries.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Advice_WhereNoSaltHelps_IsNone()
    {
        CalculatorModel model = new() { TargetText = "N=150 P=50 K=210 Ca=160 Mg=50 Se=0.01 L=100" };
        model.Selected.Remove("Copper Sulfate Pentahydrate").Should().BeTrue();
        model.Recalculate();

        model.UncoveredElements.Should().Equal("Se");
        model.Advice.Should().BeNull();
    }

    /// <summary>
    /// A zero keeps the element out where an empty field would let it in: two sentences on the page, two answers here.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void AZero_KeepsTheElementOut_AndAnEmptyFieldDoesNot()
    {
        const string Target = "N=150 P=50 K=210 Ca=160 Mg=50";
        string[] shelf = ["calcium-nitrate-greenhouse", "potassium-nitrate", "monopotassium-phosphate", "magnesium-sulfate", "potassium-sulfate", "magnesium-nitrate"];

        With($"{Target} L=100", shelf).Recipes[0].InTank.Sulfur.Value.Should().BeGreaterThan(50);
        With($"{Target} S=0 L=100", shelf).Recipes[0].InTank.Sulfur.Value.Should().Be(0);
    }

    /// <summary>The scales travel in a link and a file once they are somebody's choice.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TheScales_SurviveALinkAndAFile()
    {
        CalculatorState written = new CalculatorModel { ScaleGrams = 0.01 }.Capture();

        CalculatorModel fromLink = new();
        fromLink.Apply(CalculatorState.FromFragment(written.ToFragment()).State!);
        CalculatorModel fromFile = new();
        fromFile.Apply(CalculatorState.FromJson(written.ToJson())!);

        fromLink.ScaleGrams.Should().Be(0.01);
        fromFile.ScaleGrams.Should().Be(0.01);
    }

    /// <summary>
    /// The link of a setup whose scales nobody touched is the one earlier versions wrote, so the setup this browser
    /// remembers from then still matches it; and a step the page does not offer is not taken.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void TheScales_AreLeftOutUntilChosen_AndOnlyTakenFromTheList()
    {
        string link = new CalculatorModel().Capture().ToFragment();
        link.Should().NotContain("sg=");

        CalculatorModel model = new() { ScaleGrams = 0.01 };
        model.Apply(CalculatorState.FromFragment(link).State!);
        model.ScaleGrams.Should().Be(0.1);

        model.Apply(new CalculatorState { ScaleGrams = -5 });
        model.ScaleGrams.Should().Be(0.1);
    }

    /// <summary>
    /// Whatever is typed lands in a message, never in an exception that takes the page down.
    /// </summary>
    /// <param name="target">The target.</param>
    [Theory]
    [InlineData("N=1e300 K=1e300 L=100")]
    [InlineData("N=1e999 L=100")]
    [InlineData("N=150 L=1e300")]
    [InlineData("N=150 L=1e999")]
    [InlineData("N=1e-300 L=1e-300")]
    [InlineData("N=150 K=210 L=0.0001")]
    [InlineData("N=NaN L=100")]
    [Trait("Category", "Unit")]
    public void Recalculate_ForAnAbsurdTarget_DoesNotThrow(string target)
    {
        CalculatorModel model = new() { TargetText = target };

        model.Invoking(m => m.Recalculate()).Should().NotThrow();
    }

    /// <summary>The same for the fields, which do not go through the parser on their way in.</summary>
    /// <param name="ppm">What was typed.</param>
    [Theory]
    [InlineData("1e999")]
    [InlineData("1e300")]
    [Trait("Category", "Unit")]
    public void Recalculate_ForAnAbsurdField_DoesNotThrow(string ppm)
    {
        CalculatorModel model = new() { Mode = WaterInputMode.Analysis };
        model.TargetFields["N"] = Numbers.ParseOrZero(ppm);
        model.Invoking(m => m.Recalculate()).Should().NotThrow();

        model = new() { Mode = WaterInputMode.Analysis };
        model.Water["Ca"] = Numbers.ParseOrZero(ppm);
        model.Invoking(m => m.Recalculate()).Should().NotThrow();

        model = new() { Liters = Numbers.ParseOrZero(ppm) };
        model.Invoking(m => m.Recalculate()).Should().NotThrow();
    }

    /// <summary>A quantity keeps the digits that matter, and one that is there never turns into nothing.</summary>
    /// <param name="value">The quantity.</param>
    /// <param name="shown">How it is written.</param>
    [Theory]
    [InlineData(0, "0")]
    [InlineData(103.94, "103.9")]
    [InlineData(1.508, "1.51")]
    [InlineData(0.126, "0.13")]
    [InlineData(0.05, "0.05")]
    [InlineData(0.00042, "0.00042")]
    [InlineData(0.0999, "0.1")]
    [Trait("Category", "Unit")]
    public void Show_KeepsWhatMatters(double value, string shown)
    {
        Numbers.Show(value).Should().Be(shown);
    }

    /// <summary>Under a gram is written in milligrams.</summary>
    /// <param name="grams">The weight.</param>
    /// <param name="shown">How it is written.</param>
    [Theory]
    [InlineData(84.21, "84.2 g")]
    [InlineData(1, "1 g")]
    [InlineData(0.99, "990 mg")]
    [InlineData(0.0126, "12.6 mg")]
    [InlineData(0.000126, "0.13 mg")]
    [Trait("Category", "Unit")]
    public void Weight_IsInMilligramsUnderAGram(double grams, string shown)
    {
        Numbers.Weight(grams).Should().Be(shown);
    }

    /// <summary>Down to a trace of a trace, what is there is never written as zero.</summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Weight_OfAnythingAtAll_IsNeverZero()
    {
        for (double grams = 1000; grams > 1e-9; grams /= 1.7)
        {
            string figure = Numbers.Weight(grams).Split(' ')[0];
            double.Parse(figure, CultureInfo.InvariantCulture).Should().BePositive(because: $"{grams} g is there");
        }
    }
}
