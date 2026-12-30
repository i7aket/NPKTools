namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Fluent builder for <see cref="WaterProfile"/>. Each element may be set at most once.
/// Elements left unset default to zero, so only name what your water analysis reports.
/// </summary>
public sealed class WaterProfileBuilder : BuilderBase<WaterProfileBuilder>
{
    private double Nitrate, Ammonium, Amide;
    private double P, K, Ca, Mg, S, Fe, Cu, Mn, Zn, B, Mo, Cl, Si, Se, Na;

    public WaterProfile Build()
    {
        return new WaterProfile(
            new NitrogenPpm(Nitrate, Ammonium, Amide),
            new PhosphorusPpm(P),
            new PotassiumPpm(K),
            new CalciumPpm(Ca),
            new MagnesiumPpm(Mg),
            new SulfurPpm(S),
            new IronPpm(Fe),
            new CopperPpm(Cu),
            new ManganesePpm(Mn),
            new ZincPpm(Zn),
            new BoronPpm(B),
            new MolybdenumPpm(Mo),
            new ChlorinePpm(Cl),
            new SiliconPpm(Si),
            new SeleniumPpm(Se),
            new SodiumPpm(Na)
        );
    }

    /// <summary>
    /// Nitrate nitrogen (NO₃-N), the form a water analysis normally reports.
    /// </summary>
    public WaterProfileBuilder AddNitrate(double value) => SetValue(ref Nitrate, value, nameof(Nitrate));
    public WaterProfileBuilder AddAmmonium(double value) => SetValue(ref Ammonium, value, nameof(Ammonium));
    public WaterProfileBuilder AddAmide(double value) => SetValue(ref Amide, value, nameof(Amide));
    public WaterProfileBuilder AddP(double value) => SetValue(ref P, value, nameof(P));
    public WaterProfileBuilder AddK(double value) => SetValue(ref K, value, nameof(K));
    public WaterProfileBuilder AddCa(double value) => SetValue(ref Ca, value, nameof(Ca));
    public WaterProfileBuilder AddMg(double value) => SetValue(ref Mg, value, nameof(Mg));
    public WaterProfileBuilder AddS(double value) => SetValue(ref S, value, nameof(S));
    public WaterProfileBuilder AddFe(double value) => SetValue(ref Fe, value, nameof(Fe));
    public WaterProfileBuilder AddCu(double value) => SetValue(ref Cu, value, nameof(Cu));
    public WaterProfileBuilder AddMn(double value) => SetValue(ref Mn, value, nameof(Mn));
    public WaterProfileBuilder AddZn(double value) => SetValue(ref Zn, value, nameof(Zn));
    public WaterProfileBuilder AddB(double value) => SetValue(ref B, value, nameof(B));
    public WaterProfileBuilder AddMo(double value) => SetValue(ref Mo, value, nameof(Mo));
    public WaterProfileBuilder AddCl(double value) => SetValue(ref Cl, value, nameof(Cl));
    public WaterProfileBuilder AddSi(double value) => SetValue(ref Si, value, nameof(Si));
    public WaterProfileBuilder AddSe(double value) => SetValue(ref Se, value, nameof(Se));
    public WaterProfileBuilder AddNa(double value) => SetValue(ref Na, value, nameof(Na));
}
