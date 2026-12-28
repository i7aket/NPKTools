using SYT.NPKTools.Fertilizers;
using Xunit;

namespace SYT.NPKTools.Tests;

public class FertilizerCollectionBuilderTests
{
    [Fact]
    [Trait("Category", "Unit")]
    public void Add_SingleFertilizer_AddsFertilizerCorrectly()
    {
        // Arrange
        FertilizerCollectionBuilder builder = new FertilizerCollectionBuilder();
        Fertilizer fertilizerResultModel = new FertilizerBuilder().AddK(38.672).AddNo3(13.854).Build();

        // Act
        builder.Add(fertilizerResultModel);
        IReadOnlyList<Fertilizer> result = builder.Build();

        // Assert
        Assert.Single(result);
        Assert.Equal(fertilizerResultModel, result[0]);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Add_DuplicateFertilizer_ThrowsInvalidOperationException()
    {
        // Arrange
        FertilizerCollectionBuilder builder = new FertilizerCollectionBuilder();
        Fertilizer fertilizerResultModel = new FertilizerBuilder().AddK(38.672).AddNo3(13.854).Build();
        builder.Add(fertilizerResultModel);

        // Act 
        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => builder.Add(fertilizerResultModel));

        //Assert
        Assert.Equal("Duplicate fertilizer detected with identical attributes.", ex.Message);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public void Build_MultipleFertilizers_BuildsCorrectCollection()
    {
        // Arrange
        FertilizerCollectionBuilder builder = new FertilizerCollectionBuilder();
        Fertilizer fert1 = new FertilizerBuilder().AddK(38.672).AddNo3(13.854).Build();
        Fertilizer fert2 = new FertilizerBuilder().AddCaNonChelated(16.972).AddNo3(11.863).Build();

        // Act
        builder.Add(fert1).Add(fert2);
        IReadOnlyList<Fertilizer> result = builder.Build();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Contains(fert1, result);
        Assert.Contains(fert2, result);
    }

    /// <summary>
    /// Chelates go beside the calcium by default. Eurofins' manual allows either tank, but fills A with
    /// them: they are sensitive to low pH, and most of the acid belongs in B.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void Chelates_ByDefault_GoToTankA()
    {
        IReadOnlyList<Fertilizer> chelates = new FertilizerCollectionBuilder()
            .IronEdta().IronDtpa().IronEddha().ManganeseEdta().ZincEdta().CopperEdta().Build();

        Assert.All(chelates, chelate => Assert.Equal(ConcentrateType.A, chelate.Type));
    }

    /// <summary>
    /// An id is a promise to every link and file that carries it. A new salt adds a line here; a line that has
    /// to be changed or removed means somebody's saved shelf is about to turn into another one.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void All_KeepsThePermanentIds()
    {
        (string Id, string Formula)[] promised =
        [
            ("calcium-nitrate-pure", "Ca(NO₃)2*4H₂O"),
            ("calcium-nitrate-greenhouse", "NH₄NO₃*5Ca(NO₃)2*10H₂O"),
            ("potassium-nitrate", "KNO₃"),
            ("magnesium-sulfate", "MgSO₄*7H₂O"),
            ("monopotassium-phosphate", "KH₂PO₄"),
            ("calcium-chloride", "CaCl₂*6H₂O"),
            ("potassium-sulfate", "K₂SO₄"),
            ("dipotassium-phosphate", "K₂HPO₄"),
            ("magnesium-nitrate", "Mg(NO₃)2*6H₂O"),
            ("ammonium-nitrate", "NH₄NO₃"),
            ("urea", "CO(NH₂)2"),
            ("urea-phosphate", "CO(NH₂)2*H₃PO₄"),
            ("monoammonium-phosphate", "NH₄H₂PO₄"),
            ("potassium-chloride", "KCl"),
            ("ammonium-chloride", "NH₄Cl"),
            ("ammonium-sulfate", "(NH₄)2SO₄"),
            ("phosphoric-acid-100", "H₃PO₄"),
            ("phosphoric-acid-75", "H₃PO₄"),
            ("phosphoric-acid-85", "H₃PO₄"),
            ("monocalcium-phosphate", "Ca(H₂PO₄)2*H₂O"),
            ("boric-acid", "H₃BO₃"),
            ("borax", "Na₂B₄O₇*10H₂O"),
            ("sodium-molybdate", "Na₂MoO₄*2H₂O"),
            ("sodium-silicate", "Na₂SiO₃"),
            ("sodium-selenate", "Na2SeO4"),
            ("iron-sulfate", "FeSO₄*7H₂O"),
            ("copper-sulfate", "CuSO₄*5H₂O"),
            ("manganese-sulfate", "MnSO₄*H₂O"),
            ("zinc-sulfate", "ZnSO₄*H₂O"),
            ("copper-nitrate", "Cu(NO₃)2*6H₂O"),
            ("zinc-nitrate", "Zn(NO₃)2*6H₂O"),
            ("iron-nitrate", "Fe(NO₃)3*9H₂O"),
            ("manganese-nitrate", "Mn(NO₃)2"),
            ("copper-edta", "C₁₀H₁₂CuN₂Na₂O₈*2H₂O"),
            ("manganese-edta", "C₁₀H₁₂N₂O₈Na₂Mn*2H₂O"),
            ("zinc-edta", "C₁₀H₁₂N₂O₈Na₂Zn*2H₂O"),
            ("iron-edta", "C₁₀H₁₂N₂O₈NaFe*3H₂O"),
            ("iron-dtpa", "Fe-DTPA"),
            ("iron-eddha", "Fe-EDDHA"),
        ];

        IReadOnlyList<Fertilizer> all = new FertilizerCollectionBuilder().All().Build();

        Assert.Equal(promised.Order(), all.Select(f => (f.CatalogueId!, f.Formula.Value)).Order());
        Assert.All(all, f => Assert.Matches("^[a-z0-9-]+$", f.CatalogueId));
        Assert.Equal(all.Count, all.Select(f => f.Name.Value).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    /// <summary>
    /// A predefined salt left out of the whole catalogue would never reach the calculator.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void All_HoldsEveryPredefinedFertilizer()
    {
        int predefined = typeof(FertilizerCollectionBuilder).GetMethods().Count(method =>
            method.ReturnType == typeof(FertilizerCollectionBuilder) && method.GetParameters().Length == 0);

        Assert.Equal(predefined - 1, new FertilizerCollectionBuilder().All().Build().Count);
    }

    /// <summary>
    /// The bag holds what Yara prints for YaraTera Calcinit, not what the pure salt's formula gives.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void CalciumNitrateGreenhouse_CarriesTheLabel()
    {
        Fertilizer bag = Assert.Single(new FertilizerCollectionBuilder().CalciumNitrateGreenhouse().Build());

        Assert.Equal(14.4, bag.Nitrogen.Nitrate);
        Assert.Equal(1.1, bag.Nitrogen.Ammonium);
        Assert.Equal(15.5, bag.Nitrogen.Value, 9);
        Assert.Equal(19, bag.Calcium.Value);
    }

    /// <summary>
    /// The optimizer hands back copies with a weight, and they are still the same salts.
    /// </summary>
    [Fact]
    [Trait("Category", "Unit")]
    public void With_KeepsTheCatalogueId()
    {
        Fertilizer salt = Assert.Single(new FertilizerCollectionBuilder().PotassiumNitrate().Build());

        Assert.Equal("potassium-nitrate", salt.With(new FertilizerWeight(5)).CatalogueId);
    }
}
