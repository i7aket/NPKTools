namespace SYT.NPKTools.Optimization;

/// <summary>
/// Fluent builder for <see cref="SolutionFinderSettings"/>. Elements left unset default to a
/// precision of zero, which leaves them unconstrained during optimization.
/// </summary>
public sealed class SolutionFinderSettingsBuilder : BuilderBase<SolutionFinderSettingsBuilder>
{
    private double N, P, K, Ca, Mg, S, Cl, Fe, Cu, Mn, Zn, B, Mo, Si, Se, Na;
    private double Accuracy = 1;

    public SolutionFinderSettings Build()
    {
        return new SolutionFinderSettings(
            new RangeFactorSettings(Accuracy),
            new NitrogenSettings(N),
            new PhosphorusSettings(P),
            new PotassiumSettings(K),
            new CalciumSettings(Ca),
            new MagnesiumSettings(Mg),
            new SulfurSettings(S),
            new ChlorineSettings(Cl),
            new IronSettings(Fe),
            new CopperSettings(Cu),
            new ManganeseSettings(Mn),
            new ZincSettings(Zn),
            new BoronSettings(B),
            new MolybdenumSettings(Mo),
            new SiliconSettings(Si),
            new SeleniumSettings(Se),
            new SodiumSettings(Na)
        );
    }
    public SolutionFinderSettingsBuilder AddRangeFactor(double value) => SetValue(ref Accuracy, value, nameof(Accuracy));
    public SolutionFinderSettingsBuilder AddN(double value) => SetValue(ref N, value, nameof(N));
    public SolutionFinderSettingsBuilder AddP(double value) => SetValue(ref P, value, nameof(P));
    public SolutionFinderSettingsBuilder AddK(double value) => SetValue(ref K, value, nameof(K));
    public SolutionFinderSettingsBuilder AddCa(double value) => SetValue(ref Ca, value, nameof(Ca));
    public SolutionFinderSettingsBuilder AddMg(double value) => SetValue(ref Mg, value, nameof(Mg));
    public SolutionFinderSettingsBuilder AddS(double value) => SetValue(ref S, value, nameof(S));
    public SolutionFinderSettingsBuilder AddCl(double value) => SetValue(ref Cl, value, nameof(Cl));
    public SolutionFinderSettingsBuilder AddFe(double value) => SetValue(ref Fe, value, nameof(Fe));
    public SolutionFinderSettingsBuilder AddCu(double value) => SetValue(ref Cu, value, nameof(Cu));
    public SolutionFinderSettingsBuilder AddMn(double value) => SetValue(ref Mn, value, nameof(Mn));
    public SolutionFinderSettingsBuilder AddZn(double value) => SetValue(ref Zn, value, nameof(Zn));
    public SolutionFinderSettingsBuilder AddB(double value) => SetValue(ref B, value, nameof(B));
    public SolutionFinderSettingsBuilder AddMo(double value) => SetValue(ref Mo, value, nameof(Mo));
    public SolutionFinderSettingsBuilder AddSi(double value) => SetValue(ref Si, value, nameof(Si));
    public SolutionFinderSettingsBuilder AddSe(double value) => SetValue(ref Se, value, nameof(Se));
    public SolutionFinderSettingsBuilder AddNa(double value) => SetValue(ref Na, value, nameof(Na));
}
