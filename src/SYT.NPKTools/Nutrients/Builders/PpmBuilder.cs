namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Fluent builder for <see cref="Ppm"/>. Each element may be set at most once.
/// </summary>
public sealed class PpmBuilder : BuilderBase<PpmBuilder>
{
    private double Nitrate, Ammonium, Amide, P, K, Ca, Mg, S, Fe, Cu, Mn, Zn, B, Mo, Cl, Si, Se, Na, Liters;

    public Ppm Build()
    {
        return new Ppm(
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
            new SodiumPpm(Na),
            new WaterVolumeLitersPpm(Liters)
        );
    }

    public PpmBuilder AddNitrate(double value) => SetValue(ref Nitrate, value, nameof(Nitrate));
    public PpmBuilder AddAmmonium(double value) => SetValue(ref Ammonium, value, nameof(Ammonium));
    public PpmBuilder AddAmide(double value) => SetValue(ref Amide, value, nameof(Amide));
    public PpmBuilder AddP(double value) => SetValue(ref P, value, nameof(P));
    public PpmBuilder AddK(double value) => SetValue(ref K, value, nameof(K));
    public PpmBuilder AddCa(double value) => SetValue(ref Ca, value, nameof(Ca));
    public PpmBuilder AddMg(double value) => SetValue(ref Mg, value, nameof(Mg));
    public PpmBuilder AddS(double value) => SetValue(ref S, value, nameof(S));
    public PpmBuilder AddFe(double value) => SetValue(ref Fe, value, nameof(Fe));
    public PpmBuilder AddCu(double value) => SetValue(ref Cu, value, nameof(Cu));
    public PpmBuilder AddMn(double value) => SetValue(ref Mn, value, nameof(Mn));
    public PpmBuilder AddZn(double value) => SetValue(ref Zn, value, nameof(Zn));
    public PpmBuilder AddB(double value) => SetValue(ref B, value, nameof(B));
    public PpmBuilder AddMo(double value) => SetValue(ref Mo, value, nameof(Mo));
    public PpmBuilder AddCl(double value) => SetValue(ref Cl, value, nameof(Cl));
    public PpmBuilder AddSi(double value) => SetValue(ref Si, value, nameof(Si));
    public PpmBuilder AddSe(double value) => SetValue(ref Se, value, nameof(Se));
    public PpmBuilder AddNa(double value) => SetValue(ref Na, value, nameof(Na));
    public PpmBuilder AddLiters(double value) => SetValue(ref Liters, value, nameof(Liters));
}
