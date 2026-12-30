namespace SYT.NPKTools.Fertilizers;

/// <summary>
/// Fluent builder for <see cref="Fertilizer"/>. Each nutrient may be set at most once;
/// setting the same one twice throws <see cref="InvalidOperationException"/>.
/// </summary>
public sealed class FertilizerBuilder : BuilderBase<FertilizerBuilder>
{
    private Guid Id = Guid.NewGuid();
    private string? CatalogueId;
    private string Name = "not provided";
    private string Formula = "not provided";
    private ConcentrateType Type;
    private double Weight;
    private double? Price;
    private double No3, Nh4, Nh2, P, K;
    private double CaNonChelated, CaEdta, MgNonChelated, MgEdta, S;
    private double FeNonChelated, FeEdta, FeDtpa, FeEddha, FeHbed, FeOrthoPart;
    private double CuNonChelated, CuEdta, MnNonChelated, MnEdta, ZnNonChelated, ZnEdta;
    private double B, Mo, Cl, Si, Se, Na;
    public Fertilizer Build()
    {
        return new Fertilizer(
            new FertilizerName(Name),
            new FertilizerFormula(Formula),
            Type,
            new FertilizerReferenceId(Id),
            new FertilizerWeight(Weight),
            Price is { } price ? new FertilizerPrice(price) : null,
            new FertilizerNitrogen(No3, Nh4, Nh2),
            new FertilizerPhosphorus(P),
            new FertilizerPotassium(K),
            new FertilizerCalcium(CaNonChelated, CaEdta),
            new FertilizerMagnesium(MgNonChelated, MgEdta),
            new FertilizerSulfur(S),
            new FertilizerIron(FeNonChelated, FeEdta, FeDtpa, FeEddha, FeHbed, FeOrthoPart),
            new FertilizerCopper(CuNonChelated, CuEdta),
            new FertilizerManganese(MnNonChelated, MnEdta),
            new FertilizerZinc(ZnNonChelated, ZnEdta),
            new FertilizerBoron(B),
            new FertilizerMolybdenum(Mo),
            new FertilizerChlorine(Cl),
            new FertilizerSilicon(Si),
            new FertilizerSelenium(Se),
            new FertilizerSodium(Na)
        )
        { CatalogueId = CatalogueId };
    }
    public FertilizerBuilder AddName(string value) => SetValue(ref Name, value, nameof(Name));
    public FertilizerBuilder AddFormula(string value) => SetValue(ref Formula, value, nameof(Formula));
    public FertilizerBuilder AddType(ConcentrateType value) => SetValue(ref Type, value, nameof(Type));
    public FertilizerBuilder AddId(Guid value) => SetValue(ref Id, value, nameof(Id));
    public FertilizerBuilder AddCatalogueId(string value) => SetValue(ref CatalogueId, value, nameof(CatalogueId));
    public FertilizerBuilder AddPrice(double value) => SetValue(ref Price, value, nameof(Price));
    public FertilizerBuilder AddNo3(double value) => SetValue(ref No3, value, nameof(No3));
    public FertilizerBuilder AddNh4(double value) => SetValue(ref Nh4, value, nameof(Nh4));
    public FertilizerBuilder AddNh2(double value) => SetValue(ref Nh2, value, nameof(Nh2));
    public FertilizerBuilder AddP(double value) => SetValue(ref P, value, nameof(P));
    public FertilizerBuilder AddK(double value) => SetValue(ref K, value, nameof(K));
    public FertilizerBuilder AddCaNonChelated(double value) => SetValue(ref CaNonChelated, value, nameof(CaNonChelated));
    public FertilizerBuilder AddCaEdta(double value) => SetValue(ref CaEdta, value, nameof(CaEdta));
    public FertilizerBuilder AddMgNonChelated(double value) => SetValue(ref MgNonChelated, value, nameof(MgNonChelated));
    public FertilizerBuilder AddMgEdta(double value) => SetValue(ref MgEdta, value, nameof(MgEdta));
    public FertilizerBuilder AddS(double value) => SetValue(ref S, value, nameof(S));
    public FertilizerBuilder AddFeNonChelated(double value) => SetValue(ref FeNonChelated, value, nameof(FeNonChelated));
    public FertilizerBuilder AddFeEdta(double value) => SetValue(ref FeEdta, value, nameof(FeEdta));
    public FertilizerBuilder AddFeDtpa(double value) => SetValue(ref FeDtpa, value, nameof(FeDtpa));
    public FertilizerBuilder AddFeEddha(double value) => SetValue(ref FeEddha, value, nameof(FeEddha));
    public FertilizerBuilder AddFeHbed(double value) => SetValue(ref FeHbed, value, nameof(FeHbed));
    public FertilizerBuilder AddFeOrthoPart(double value) => SetValue(ref FeOrthoPart, value, nameof(FeOrthoPart));
    public FertilizerBuilder AddCuNonChelated(double value) => SetValue(ref CuNonChelated, value, nameof(CuNonChelated));
    public FertilizerBuilder AddCuEdta(double value) => SetValue(ref CuEdta, value, nameof(CuEdta));
    public FertilizerBuilder AddMnNonChelated(double value) => SetValue(ref MnNonChelated, value, nameof(MnNonChelated));
    public FertilizerBuilder AddMnEdta(double value) => SetValue(ref MnEdta, value, nameof(MnEdta));
    public FertilizerBuilder AddZnNonChelated(double value) => SetValue(ref ZnNonChelated, value, nameof(ZnNonChelated));
    public FertilizerBuilder AddZnEdta(double value) => SetValue(ref ZnEdta, value, nameof(ZnEdta));
    public FertilizerBuilder AddB(double value) => SetValue(ref B, value, nameof(B));
    public FertilizerBuilder AddMo(double value) => SetValue(ref Mo, value, nameof(Mo));
    public FertilizerBuilder AddCl(double value) => SetValue(ref Cl, value, nameof(Cl));
    public FertilizerBuilder AddSi(double value) => SetValue(ref Si, value, nameof(Si));
    public FertilizerBuilder AddSe(double value) => SetValue(ref Se, value, nameof(Se));
    public FertilizerBuilder AddNa(double value) => SetValue(ref Na, value, nameof(Na));
    public FertilizerBuilder AddWeight(double value) => SetValue(ref Weight, value, nameof(Weight));
}
