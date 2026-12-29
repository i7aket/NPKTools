using SYT.NPKTools.Fertilizers;
using SYT.NPKTools.Nutrients;
using SYT.NPKTools.Optimization;
using Xunit;

namespace SYT.NPKTools.IntegrationTests;

public class FertilizerOptimizationServiceTests
{
    protected IFertilizerOptimizationService FertilizerOptimizationService;
    protected IPpmCalculationService Calc;

    public FertilizerOptimizationServiceTests()
    {
        // Exercises the shipped default. The OR-Tools backend has its own tests, and
        // SolverEquivalenceTests proves the two agree on every preset bundle.
        IOptimizationProblemSolver solver = new SimplexOptimizationSolver();
        IOptimizationProblemMapper mapper = new OptimizationProblemMapper();
        IFertilizerOptimizer optimizer = new FertilizerOptimizationAdapter(solver, mapper);
        IFertilizerBundleRepository bundles = new FertilizerBundleRepository();
        FertilizerOptimizationService = new FertilizerOptimizationService(optimizer, bundles);

        Calc = new PpmCalculationService();
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void FindMacroSolutions_WithValidTarget_ReturnsSolutions()
    {
        PpmTarget target = new PpmTargetBuilder()
            .AddN(100)
            .AddP(50)
            .AddK(150)
            .AddMg(60)
            .AddCa(60)
            .AddS(80)
            .Build();

        Solutions result = FertilizerOptimizationService.FindMacroSolutions(target);

        const double tolerance = 0.00001;

        foreach (Solution solution in result)
        {
            Ppm solutionPpm = Calc.CalculatePpm(solution);
            Assert.InRange(solutionPpm.Nitrogen.Value, target.N.Value - tolerance, target.N.Value + tolerance);
            Assert.InRange(solutionPpm.Phosphorus.Value, target.P.Value - tolerance, target.P.Value + tolerance);
            Assert.InRange(solutionPpm.Potassium.Value, target.K.Value - tolerance, target.K.Value + tolerance);
            Assert.InRange(solutionPpm.Magnesium.Value, target.Mg.Value - tolerance, target.Mg.Value + tolerance);
            Assert.InRange(solutionPpm.Calcium.Value, target.Ca.Value - tolerance, target.Ca.Value + tolerance);
        }

        Assert.NotNull(result);
        Assert.NotEmpty(result);
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void FindMicroSolutions_WithValidTarget_ReturnsSolutions()
    {
        PpmTarget target = new PpmTargetBuilder()
            .AddFe(2)
            .AddCu(0.05)
            .AddMn(0.55)
            .AddZn(0.33)
            .AddB(0.28)
            .AddMo(0.05)
            .AddSi(0.01)
            .AddSe(0.01)
            .Build();

        Solutions result = FertilizerOptimizationService.FindMicroSolutions(target);

        const double tolerance = 0.00001;

        foreach (Solution solution in result)
        {
            Ppm solutionPpm = Calc.CalculatePpm(solution);
            Assert.InRange(solutionPpm.Iron.Value, target.Fe.Value - tolerance, target.Fe.Value + tolerance);
            Assert.InRange(solutionPpm.Copper.Value, target.Cu.Value - tolerance, target.Cu.Value + tolerance);
            Assert.InRange(solutionPpm.Manganese.Value, target.Mn.Value - tolerance, target.Mn.Value + tolerance);
            Assert.InRange(solutionPpm.Zinc.Value, target.Zn.Value - tolerance, target.Zn.Value + tolerance);
            Assert.InRange(solutionPpm.Boron.Value, target.B.Value - tolerance, target.B.Value + tolerance);
            Assert.InRange(solutionPpm.Molybdenum.Value, target.Mo.Value - tolerance, target.Mo.Value + tolerance);
            Assert.InRange(solutionPpm.Silicon.Value, target.Si.Value - tolerance, target.Si.Value + tolerance);
            Assert.InRange(solutionPpm.Selenium.Value, target.Se.Value - tolerance, target.Se.Value + tolerance);
        }

        Assert.NotNull(result);
        Assert.NotEmpty(result);
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void FindSolutions_WithValidTarget_ReturnsSolutions()
    {
        PpmTarget target = new PpmTargetBuilder()
            .AddN(150)
            .AddP(50)
            .AddK(200)
            .AddMg(60)
            .AddCa(100)
            .AddS(100)
            .AddFe(2)
            .AddCu(0.05)
            .AddMn(0.55)
            .AddZn(0.33)
            .AddB(0.28)
            .AddMo(0.05)
            .AddCl(0.01)
            .AddSi(0.01)
            .AddSe(0.01)
            .Build();

        FertilizerSolutions result = FertilizerOptimizationService.FindSolutions(target);

        const double tolerance = 0.00001;

        foreach (Solution solution in result.Macro)
        {
            Ppm solutionPpm = Calc.CalculatePpm(solution);
            Assert.InRange(solutionPpm.Nitrogen.Value, target.N.Value - tolerance, target.N.Value + tolerance);
            Assert.InRange(solutionPpm.Phosphorus.Value, target.P.Value - tolerance, target.P.Value + tolerance);
            Assert.InRange(solutionPpm.Potassium.Value, target.K.Value - tolerance, target.K.Value + tolerance);
            Assert.InRange(solutionPpm.Magnesium.Value, target.Mg.Value - tolerance, target.Mg.Value + tolerance);
            Assert.InRange(solutionPpm.Calcium.Value, target.Ca.Value - tolerance, target.Ca.Value + tolerance);
            Assert.InRange(solutionPpm.Chlorine.Value, target.Cl.Value - tolerance, target.Cl.Value + tolerance);
        }

        foreach (Solution solution in result.Micro)
        {
            Ppm solutionPpm = Calc.CalculatePpm(solution);
            Assert.InRange(solutionPpm.Iron.Value, target.Fe.Value - tolerance, target.Fe.Value + tolerance);
            Assert.InRange(solutionPpm.Copper.Value, target.Cu.Value - tolerance, target.Cu.Value + tolerance);
            Assert.InRange(solutionPpm.Manganese.Value, target.Mn.Value - tolerance, target.Mn.Value + tolerance);
            Assert.InRange(solutionPpm.Zinc.Value, target.Zn.Value - tolerance, target.Zn.Value + tolerance);
            Assert.InRange(solutionPpm.Boron.Value, target.B.Value - tolerance, target.B.Value + tolerance);
            Assert.InRange(solutionPpm.Molybdenum.Value, target.Mo.Value - tolerance, target.Mo.Value + tolerance);
            Assert.InRange(solutionPpm.Silicon.Value, target.Si.Value - tolerance, target.Si.Value + tolerance);
            Assert.InRange(solutionPpm.Selenium.Value, target.Se.Value - tolerance, target.Se.Value + tolerance);
        }
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void FindSolutions_WithTargetCu_EqualsOne_ReturnsSolutions()
    {
        PpmTarget target = new PpmTargetBuilder()
            .AddCu(1)
            .Build();

        FertilizerSolutions result = FertilizerOptimizationService.FindSolutions(target);

        const double tolerance = 0.01;

        Assert.Empty(result.Macro);
        Assert.NotEmpty(result.Micro);

        foreach (Solution solution in result.Micro)
        {
            Ppm solutionPpm = Calc.CalculatePpm(solution);
            Assert.InRange(solutionPpm.Copper.Value, target.Cu.Value - tolerance, target.Cu.Value + tolerance);
        }
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void FindSolutions_WithTargetN_EqualsOne_ReturnsSolutions()
    {
        PpmTarget target = new PpmTargetBuilder()
            .AddN(1)
            .Build();

        FertilizerSolutions result = FertilizerOptimizationService.FindSolutions(target);

        const double tolerance = 0.01;

        Assert.Empty(result.Micro);
        Assert.NotEmpty(result.Macro);

        foreach (Solution solution in result.Macro)
        {
            Ppm solutionPpm = Calc.CalculatePpm(solution);
            Assert.InRange(solutionPpm.Nitrogen.Value, target.N.Value - tolerance, target.N.Value + tolerance);
        }
    }

    /// <summary>
    /// A recipe that misses the sulfur it was asked for is not a solution. The search used to add some that ignored
    /// it: here 6 of 11, down to 4.5 ppm for a target of 60.
    /// </summary>
    /// <param name="sulfur">The sulfur asked for, in ppm. Zero is a target too, and no recipe here meets it.</param>
    [Theory]
    [InlineData(60)]
    [InlineData(0)]
    [Trait("Category", "Integration")]
    public void FindMacroSolutions_WithASulfurTarget_MeetsItInEverySolution(double sulfur)
    {
        Solutions found = FertilizerOptimizationService.FindMacroSolutions(new PpmTargetParser().Parse(
            FormattableString.Invariant($"N=150 P=50 K=200 Ca=100 Mg=50 S={sulfur} L=100")));

        Assert.True(sulfur == 0 || found.Count > 0);
        Assert.All(found, solution => Assert.Equal(sulfur, Calc.CalculatePpm(solution, solution.WaterLiters).Sulfur.Value, 0.01));
    }

    /// <summary>
    /// A target that says nothing about sulfur takes what comes with the magnesium and the potassium.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void FindMacroSolutions_WithoutASulfurTarget_LeavesSulfurOpen()
    {
        Solutions found = FertilizerOptimizationService.FindMacroSolutions(
            new PpmTargetParser().Parse("N=150 P=50 K=200 Ca=100 Mg=50 L=100"));

        Assert.NotEmpty(found);
        Assert.Contains(found, solution => Calc.CalculatePpm(solution, solution.WaterLiters).Sulfur.Value > 50);
    }

    /// <summary>
    /// An EDTA chelate brings sodium with its metal, and the tank reports it: 5.46 parts for 13.262 of iron.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void FindMicroSolutions_WithAnEdtaChelate_ReportsItsSodium()
    {
        IReadOnlyList<Fertilizer> shelf = new FertilizerCollectionBuilder().IronEdta().Build();
        IFertilizerOptimizationService service = NpkTools.CreateOptimizationService(shelf);

        Solution recipe = Assert.Single(service.FindMicroSolutions(NpkTools.CreateTargetParser().Parse("Fe=2 L=100")));

        Ppm tank = NpkTools.CreatePpmCalculator().CalculatePpm([.. recipe], recipe.WaterLiters);
        Assert.Equal(2, tank.Iron.Value, 2);
        Assert.Equal(2 * 5.46 / 13.262, tank.Sodium.Value, 2);
    }
}
