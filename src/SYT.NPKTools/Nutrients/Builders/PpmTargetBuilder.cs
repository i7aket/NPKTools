namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Fluent builder for <see cref="PpmTarget"/>. Each element may be set at most once.
/// Elements left unset read as zero and are listed in <see cref="PpmTarget.Unset"/>, and the water volume
/// defaults to one liter.
/// </summary>
public sealed class PpmTargetBuilder : BuilderBase<PpmTargetBuilder>
{
    private double N, P, K, Ca, Mg, S, Fe, Cu, Mn, Zn, B, Mo, Cl, Si, Se, Na;
    private double Liters = 1;

    public PpmTarget Build()
    {
        return new PpmTarget(
            new NitrogenPpmTarget(N),
            new PhosphorusPpmTarget(P),
            new PotassiumPpmTarget(K),
            new CalciumPpmTarget(Ca),
            new MagnesiumPpmTarget(Mg),
            new SulfurPpmTarget(S),
            new IronPpmTarget(Fe),
            new CopperPpmTarget(Cu),
            new ManganesePpmTarget(Mn),
            new ZincPpmTarget(Zn),
            new BoronPpmTarget(B),
            new MolybdenumPpmTarget(Mo),
            new ChlorinePpmTarget(Cl),
            new SiliconPpmTarget(Si),
            new SeleniumPpmTarget(Se),
            new SodiumPpmTarget(Na),
            new WaterVolumeLitersPpmTarget(Liters)
        )
        {
            Unset = ElementGroups.All.Where(element => !PropertiesSet.Contains(element)).ToHashSet()
        };
    }

    public PpmTargetBuilder AddN(double value) => SetValue(ref N, value, nameof(N));
    public PpmTargetBuilder AddP(double value) => SetValue(ref P, value, nameof(P));
    public PpmTargetBuilder AddK(double value) => SetValue(ref K, value, nameof(K));
    public PpmTargetBuilder AddCa(double value) => SetValue(ref Ca, value, nameof(Ca));
    public PpmTargetBuilder AddMg(double value) => SetValue(ref Mg, value, nameof(Mg));
    public PpmTargetBuilder AddS(double value) => SetValue(ref S, value, nameof(S));
    public PpmTargetBuilder AddFe(double value) => SetValue(ref Fe, value, nameof(Fe));
    public PpmTargetBuilder AddCu(double value) => SetValue(ref Cu, value, nameof(Cu));
    public PpmTargetBuilder AddMn(double value) => SetValue(ref Mn, value, nameof(Mn));
    public PpmTargetBuilder AddZn(double value) => SetValue(ref Zn, value, nameof(Zn));
    public PpmTargetBuilder AddB(double value) => SetValue(ref B, value, nameof(B));
    public PpmTargetBuilder AddMo(double value) => SetValue(ref Mo, value, nameof(Mo));
    public PpmTargetBuilder AddCl(double value) => SetValue(ref Cl, value, nameof(Cl));
    public PpmTargetBuilder AddSi(double value) => SetValue(ref Si, value, nameof(Si));
    public PpmTargetBuilder AddSe(double value) => SetValue(ref Se, value, nameof(Se));
    public PpmTargetBuilder AddNa(double value) => SetValue(ref Na, value, nameof(Na));
    public PpmTargetBuilder AddLiters(double value) => SetValue(ref Liters, value, nameof(Liters));
}
