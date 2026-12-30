using SYT.NPKTools.Internal;
using SYT.NPKTools.Fertilizers;

namespace SYT.NPKTools;

/// <summary>
/// Builds a collection of fertilizers. This builder allows for the creation of complex
/// fertilizer mixes by adding predefined or custom fertilizers.
/// </summary>
public sealed class FertilizerCollectionBuilder
{
    private readonly HashSet<Fertilizer> _selectedFertilizer = new(new FertilizerAttributesComparer());

    /// <summary>
    /// Adds a fertilizer optimization model to the collection.
    /// </summary>
    /// <param name="fertilizer">The fertilizer model to add.</param>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    /// <exception cref="ArgumentException">Thrown if a duplicate fertilizer is attempted to be added.</exception>
    public FertilizerCollectionBuilder Add(Fertilizer fertilizer)
    {
        ThrowIf.Duplicate(_selectedFertilizer, fertilizer);
        return this;
    }

    /// <summary>
    /// Adds the pure calcium nitrate tetrahydrate, a laboratory salt, to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    /// <remarks>
    /// Not what a bag sold as calcium nitrate holds. That is <see cref="CalciumNitrateGreenhouse"/>, and weighing
    /// it out by this salt's figures gives nearly a third more nitrogen from it and an eighth more calcium.
    /// </remarks>
    public FertilizerCollectionBuilder CalciumNitrateTetrahydrate() => Add(new FertilizerBuilder()
        .AddCatalogueId("calcium-nitrate-pure")
        .AddName("Calcium Nitrate, Pure Tetrahydrate (11.9% N, 17% Ca)")
        .AddFormula("Ca(NO₃)2*4H₂O")
        .AddType(ConcentrateType.A)
        .AddCaNonChelated(16.972)
        .AddNo3(11.863).Build());

    /// <summary>
    /// Adds greenhouse-grade calcium nitrate, the granules sold by the bag, to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    /// <remarks>
    /// The composition is the label's, not the formula's: 14.4% nitrate and 1.1% ammonium nitrogen, 19% calcium,
    /// as Yara prints for YaraTera Calcinit
    /// (https://www.yara.co.uk/crop-nutrition/fertiliser/yaratera/yaratera-calcinit/). The product is a double
    /// salt whose ideal formula gives 14.3, 1.3 and 18.5. Yara's US label splits the same 15.5% as 14.5 and 1.0.
    /// </remarks>
    public FertilizerCollectionBuilder CalciumNitrateGreenhouse() => Add(new FertilizerBuilder()
        .AddCatalogueId("calcium-nitrate-greenhouse")
        .AddName("Calcium Nitrate, Greenhouse Grade (15.5% N, 19% Ca)")
        .AddFormula("NH₄NO₃*5Ca(NO₃)2*10H₂O")
        .AddType(ConcentrateType.A)
        .AddCaNonChelated(19)
        .AddNo3(14.4)
        .AddNh4(1.1).Build());

    /// <summary>
    /// Adds a predefined Potassium Nitrate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder PotassiumNitrate() => Add(new FertilizerBuilder()
        .AddCatalogueId("potassium-nitrate")
        .AddName("Potassium Nitrate")
        .AddFormula("KNO₃")
        .AddType(ConcentrateType.A)
        .AddNo3(13.854)
        .AddK(38.672).Build());

    /// <summary>
    /// Adds a predefined Magnesium Sulfate (Epsom Salt) fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder MagnesiumSulfate() => Add(new FertilizerBuilder()
        .AddCatalogueId("magnesium-sulfate")
        .AddName("Magnesium Sulfate Heptahydrate (MGS)")
        .AddFormula("MgSO₄*7H₂O")
        .AddType(ConcentrateType.B)
        .AddMgNonChelated(9.861)
        .AddS(13.008).Build());

    /// <summary>
    /// Adds a predefined Mono Potassium Phosphate (MKP) fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder Mkp() => Add(new FertilizerBuilder()
        .AddCatalogueId("monopotassium-phosphate")
        .AddName("Potassium Dihydrogen Phosphate (MKP)")
        .AddFormula("KH₂PO₄")
        .AddType(ConcentrateType.B)
        .AddP(22.761)
        .AddK(28.731).Build());

    /// <summary>
    /// Adds a predefined Calcium Chloride fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder CalciumChloride() => Add(new FertilizerBuilder()
        .AddCatalogueId("calcium-chloride")
        .AddName("Calcium Chloride Hexahydrate (CALC)")
        .AddFormula("CaCl₂*6H₂O")
        .AddType(ConcentrateType.A)
        .AddCaNonChelated(18.295)
        .AddCl(32.364).Build());

    /// <summary>
    /// Adds a predefined Sulfate of Potash (SOP) fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder Sop() => Add(new FertilizerBuilder()
        .AddCatalogueId("potassium-sulfate")
        .AddName("Potassium Sulfate (SOP)")
        .AddFormula("K₂SO₄")
        .AddType(ConcentrateType.B)
        .AddK(44.875)
        .AddS(18.399).Build());

    /// <summary>
    /// Adds a predefined Dipotassium Phosphate (DKP) fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder Dkp() => Add(new FertilizerBuilder()
        .AddCatalogueId("dipotassium-phosphate")
        .AddName("Potassium Dibasic Phosphate")
        .AddFormula("K₂HPO₄")
        .AddType(ConcentrateType.B)
        .AddP(17.783)
        .AddK(44.896).Build());

    /// <summary>
    /// Adds a predefined Magnesium Nitrate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder Mag() => Add(new FertilizerBuilder()
        .AddCatalogueId("magnesium-nitrate")
        .AddName("Magnesium Nitrate Hexahydrate (MAG)")
        .AddFormula("Mg(NO₃)2*6H₂O")
        .AddType(ConcentrateType.A)
        .AddMgNonChelated(9.479)
        .AddNo3(10.926).Build());

    /// <summary>
    /// Adds a predefined Ammonium Nitrate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder AmmoniumNitrate() => Add(new FertilizerBuilder()
        .AddCatalogueId("ammonium-nitrate")
        .AddName("Ammonium Nitrate")
        .AddFormula("NH₄NO₃")
        .AddType(ConcentrateType.A)
        .AddNh4(17.499)
        .AddNo3(17.499).Build());

    /// <summary>
    /// Adds a predefined Urea fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder Urea() => Add(new FertilizerBuilder()
        .AddCatalogueId("urea")
        .AddName("Urea")
        .AddFormula("CO(NH₂)2")
        .AddType(ConcentrateType.A)
        .AddNh2(46.646).Build());

    /// <summary>
    /// Adds a predefined Urea Phosphate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder UreaPhosphate() => Add(new FertilizerBuilder()
        .AddCatalogueId("urea-phosphate")
        .AddName("Urea Phosphate (UP)")
        .AddFormula("CO(NH₂)2*H₃PO₄")
        .AddType(ConcentrateType.B)
        .AddNh2(17.725)
        .AddP(19.597).Build());

    /// <summary>
    /// Adds a predefined Monoammonium Phosphate (MAP) fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder Map() => Add(new FertilizerBuilder()
        .AddCatalogueId("monoammonium-phosphate")
        .AddName("Monoammonium Phosphate")
        .AddFormula("NH₄H₂PO₄")
        .AddType(ConcentrateType.B)
        .AddNh4(12.177)
        .AddP(26.928).Build());

    /// <summary>
    /// Adds a predefined Muriate of Potash (MOP) fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder Mop() => Add(new FertilizerBuilder()
        .AddCatalogueId("potassium-chloride")
        .AddName("Potassium Chloride")
        .AddFormula("KCl")
        .AddType(ConcentrateType.A)
        .AddK(52.447)
        .AddCl(47.553).Build());

    /// <summary>
    /// Adds a predefined Ammonium Chloride fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder AmmoniumChloride() => Add(new FertilizerBuilder()
        .AddCatalogueId("ammonium-chloride")
        .AddName("Ammonium Chloride")
        .AddFormula("NH₄Cl")
        .AddType(ConcentrateType.A)
        .AddNh4(26.187)
        .AddCl(66.275).Build());

    /// <summary>
    /// Adds a predefined Ammonium Sulfate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder AmmoniumSulfate() => Add(new FertilizerBuilder()
        .AddCatalogueId("ammonium-sulfate")
        .AddName("Ammonium Sulfate")
        .AddFormula("(NH₄)2SO₄")
        .AddType(ConcentrateType.B)
        .AddNh4(21.201)
        .AddS(24.263).Build());

    /// <summary>
    /// Adds anhydrous phosphoric acid to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    /// <remarks>
    /// Bottles are sold diluted: see <see cref="PhosphoricAcid75"/> and <see cref="PhosphoricAcid85"/>.
    /// </remarks>
    public FertilizerCollectionBuilder PhosphoricAcid() => Add(new FertilizerBuilder()
        .AddCatalogueId("phosphoric-acid-100")
        .AddName("Phosphoric Acid 100%")
        .AddFormula("H₃PO₄")
        .AddType(ConcentrateType.B)
        .AddP(31.608).Build());

    /// <summary>
    /// Adds 75% phosphoric acid, by weight, to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    /// <remarks>
    /// The rest is water, so the phosphorus is 75% of the pure acid's. The weight is of the liquid, in grams;
    /// <see cref="Nutrients.Acid.Phosphoric75"/> carries the density to turn it into millilitres.
    /// </remarks>
    public FertilizerCollectionBuilder PhosphoricAcid75() => Add(new FertilizerBuilder()
        .AddCatalogueId("phosphoric-acid-75")
        .AddName("Phosphoric Acid 75%")
        .AddFormula("H₃PO₄")
        .AddType(ConcentrateType.B)
        .AddP(23.706).Build());

    /// <summary>
    /// Adds 85% phosphoric acid, by weight, to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    /// <remarks>
    /// The rest is water, so the phosphorus is 85% of the pure acid's. The weight is of the liquid, in grams;
    /// <see cref="Nutrients.Acid.Phosphoric85"/> carries the density to turn it into millilitres.
    /// </remarks>
    public FertilizerCollectionBuilder PhosphoricAcid85() => Add(new FertilizerBuilder()
        .AddCatalogueId("phosphoric-acid-85")
        .AddName("Phosphoric Acid 85%")
        .AddFormula("H₃PO₄")
        .AddType(ConcentrateType.B)
        .AddP(26.867).Build());

    /// <summary>
    /// Adds a predefined Calcium Monobasic Phosphate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder CalciumMonobasicPhosphate() => Add(new FertilizerBuilder()
        .AddCatalogueId("monocalcium-phosphate")
        .AddName("Calcium Monobasic Phosphate")
        .AddFormula("Ca(H₂PO₄)2*H₂O")
        .AddType(ConcentrateType.B)
        .AddCaNonChelated(15.9)
        .AddP(24.576).Build());

    /// <summary>
    /// Adds a predefined Boric Acid fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder BoricAcid() => Add(new FertilizerBuilder()
        .AddCatalogueId("boric-acid")
        .AddName("Boric Acid")
        .AddFormula("H₃BO₃")
        .AddType(ConcentrateType.B)
        .AddB(17.483).Build());

    /// <summary>
    /// Adds a predefined Sodium Borate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder SodiumBorate() => Add(new FertilizerBuilder()
        .AddCatalogueId("borax")
        .AddName("Sodium Borate Decahydrate")
        .AddFormula("Na₂B₄O₇*10H₂O")
        .AddType(ConcentrateType.B)
        .AddB(11.338)
        .AddNa(12.057).Build());

    /// <summary>
    /// Adds a predefined Sodium Molybdate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder SodiumMolybdate() => Add(new FertilizerBuilder()
        .AddCatalogueId("sodium-molybdate")
        .AddName("Sodium Molybdate Dihydrate")
        .AddFormula("Na₂MoO₄*2H₂O")
        .AddType(ConcentrateType.B)
        .AddMo(39.656)
        .AddNa(19.003).Build());

    /// <summary>
    /// Adds a predefined Sodium Silicate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder SodiumSilicate() => Add(new FertilizerBuilder()
        .AddCatalogueId("sodium-silicate")
        .AddName("Sodium Silicate")
        .AddFormula("Na₂SiO₃")
        .AddType(ConcentrateType.B)
        .AddSi(23.009)
        .AddNa(37.669).Build());

    /// <summary>
    /// Adds a predefined Sodium Selenate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder SodiumSelenate() => Add(new FertilizerBuilder()
        .AddCatalogueId("sodium-selenate")
        .AddName("Sodium Selenate")
        .AddFormula("Na2SeO4")
        .AddType(ConcentrateType.B)
        .AddSe(41.795)
        .AddNa(24.335).Build());

    /// <summary>
    /// Adds a predefined Iron Sulfate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder IronSulfate() => Add(new FertilizerBuilder()
        .AddCatalogueId("iron-sulfate")
        .AddName("Iron(II) Sulfate Heptahydrate")
        .AddFormula("FeSO₄*7H₂O")
        .AddType(ConcentrateType.B)
        .AddFeNonChelated(20.088)
        .AddS(11.532).Build());

    /// <summary>
    /// Adds a predefined Copper Sulfate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder CopperSulfate() => Add(new FertilizerBuilder()
        .AddCatalogueId("copper-sulfate")
        .AddName("Copper Sulfate Pentahydrate")
        .AddFormula("CuSO₄*5H₂O")
        .AddType(ConcentrateType.B)
        .AddCuNonChelated(25.451)
        .AddS(12.841).Build());

    /// <summary>
    /// Adds a predefined Manganese Sulfate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder ManganeseSulfate() => Add(new FertilizerBuilder()
        .AddCatalogueId("manganese-sulfate")
        .AddName("Manganese Sulfate Monohydrate")
        .AddFormula("MnSO₄*H₂O")
        .AddType(ConcentrateType.B)
        .AddMnNonChelated(32.506)
        .AddS(18.969).Build());

    /// <summary>
    /// Adds a predefined Zinc Sulfate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder ZincSulfate() => Add(new FertilizerBuilder()
        .AddCatalogueId("zinc-sulfate")
        .AddName("Zinc Sulfate Monohydrate")
        .AddFormula("ZnSO₄*H₂O")
        .AddType(ConcentrateType.B)
        .AddZnNonChelated(36.433)
        .AddS(17.866).Build());

    /// <summary>
    /// Adds a predefined Copper Nitrate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder CopperNitrate() => Add(new FertilizerBuilder()
        .AddCatalogueId("copper-nitrate")
        .AddName("Copper Nitrate Hexahydrate")
        .AddFormula("Cu(NO₃)2*6H₂O")
        .AddType(ConcentrateType.A)
        .AddCuNonChelated(21.494)
        .AddNo3(9.476).Build());

    /// <summary>
    /// Adds a predefined Zinc Nitrate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder ZincNitrate() => Add(new FertilizerBuilder()
        .AddCatalogueId("zinc-nitrate")
        .AddName("Zinc Nitrate Hexahydrate")
        .AddFormula("Zn(NO₃)2*6H₂O")
        .AddType(ConcentrateType.A)
        .AddZnNonChelated(21.978)
        .AddNo3(9.417).Build());

    /// <summary>
    /// Adds a predefined Iron Nitrate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder IronNitrate() => Add(new FertilizerBuilder()
        .AddCatalogueId("iron-nitrate")
        .AddName("Iron(III) Nitrate Nonahydrate")
        .AddFormula("Fe(NO₃)3*9H₂O")
        .AddType(ConcentrateType.A)
        .AddFeNonChelated(13.823)
        .AddNo3(10.401).Build());

    /// <summary>
    /// Adds a predefined Manganese Nitrate fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder ManganeseNitrate() => Add(new FertilizerBuilder()
        .AddCatalogueId("manganese-nitrate")
        .AddName("Manganese Nitrate")
        .AddFormula("Mn(NO₃)2")
        .AddType(ConcentrateType.A)
        .AddMnNonChelated(30.701)
        .AddNo3(15.655).Build());

    /// <summary>
    /// Adds a predefined Chelated Copper (EDTA) fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder CopperEdta() => Add(new FertilizerBuilder()
        .AddCatalogueId("copper-edta")
        .AddName("EDTA Cu15%")
        .AddFormula("C₁₀H₁₂CuN₂Na₂O₈*2H₂O")
        .AddType(ConcentrateType.A)
        .AddCuEdta(14.65)
        .AddNa(10.6).Build());

    /// <summary>
    /// Adds a predefined Chelated Manganese (EDTA) fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder ManganeseEdta() => Add(new FertilizerBuilder()
        .AddCatalogueId("manganese-edta")
        .AddName("EDTA Mn13%")
        .AddFormula("C₁₀H₁₂N₂O₈Na₂Mn*2H₂O")
        .AddType(ConcentrateType.A)
        .AddMnEdta(12.922)
        .AddNa(10.815).Build());

    /// <summary>
    /// Adds a predefined Chelated Zinc (EDTA) fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder ZincEdta() => Add(new FertilizerBuilder()
        .AddCatalogueId("zinc-edta")
        .AddName("EDTA Zn15%")
        .AddFormula("C₁₀H₁₂N₂O₈Na₂Zn*2H₂O")
        .AddType(ConcentrateType.A)
        .AddZnEdta(15.009)
        .AddNa(10.556).Build());

    /// <summary>
    /// Adds a predefined Chelated Iron (EDTA) fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    public FertilizerCollectionBuilder IronEdta() => Add(new FertilizerBuilder()
        .AddCatalogueId("iron-edta")
        .AddName("EDTA Fe13%")
        .AddFormula("C₁₀H₁₂N₂O₈NaFe*3H₂O")
        .AddType(ConcentrateType.A)
        .AddFeEdta(13.262)
        .AddNa(5.46).Build());

    /// <summary>
    /// Adds a solid Fe-DTPA chelate with 11.6% iron to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    /// <remarks>
    /// The iron is the figure for D-Fe-11 in Eurofins' <em>Manual Nutrient Solutions</em>
    /// (https://cdnmedia.eurofins.com/european-west/media/953249/160825_manual_nutrient_solutions_digital_en.pdf),
    /// which describes the product as low in sodium without giving a number. None is recorded here, so a recipe
    /// does not report the sodium this chelate may bring. Other products differ in strength: go by the bag.
    /// </remarks>
    public FertilizerCollectionBuilder IronDtpa() => Add(new FertilizerBuilder()
        .AddCatalogueId("iron-dtpa")
        .AddName("DTPA Fe11.6%")
        .AddFormula("Fe-DTPA")
        .AddType(ConcentrateType.A)
        .AddFeDtpa(11.6).Build());

    /// <summary>
    /// Adds a solid Fe-EDDHA chelate with 6% iron to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    /// <remarks>
    /// The iron is the figure in Eurofins' <em>Manual Nutrient Solutions</em>, the source given for
    /// <see cref="IronDtpa"/>. The manual says nothing about sodium in EDDHA products, so none is recorded. Only the
    /// ortho-ortho part of the iron stays chelated at high pH; that share is on the label and is not modelled.
    /// </remarks>
    public FertilizerCollectionBuilder IronEddha() => Add(new FertilizerBuilder()
        .AddCatalogueId("iron-eddha")
        .AddName("EDDHA Fe6%")
        .AddFormula("Fe-EDDHA")
        .AddType(ConcentrateType.A)
        .AddFeEddha(6).Build());

    /// <summary>
    /// Adds every predefined fertilizer to the collection.
    /// </summary>
    /// <returns>The same FertilizerCollectionBuilder instance to allow for method chaining.</returns>
    /// <remarks>
    /// Wider than the bundles <see cref="NpkTools.CreateBundleRepository()"/> gives: it includes both calcium
    /// nitrates, the diluted phosphoric acids and the Fe-DTPA and Fe-EDDHA chelates. Pick from it rather than
    /// passing all of it to a search, unless you own all of it.
    /// </remarks>
    public FertilizerCollectionBuilder All() =>
        CalciumNitrateTetrahydrate().CalciumNitrateGreenhouse().PotassiumNitrate().MagnesiumSulfate().Mkp()
            .CalciumChloride().Sop().Dkp().Mag().AmmoniumNitrate().Urea().UreaPhosphate().Map().Mop()
            .AmmoniumChloride().AmmoniumSulfate().PhosphoricAcid().PhosphoricAcid75().PhosphoricAcid85()
            .CalciumMonobasicPhosphate()
            .BoricAcid().SodiumBorate().SodiumMolybdate().SodiumSilicate().SodiumSelenate()
            .IronSulfate().CopperSulfate().ManganeseSulfate().ZincSulfate()
            .CopperNitrate().ZincNitrate().IronNitrate().ManganeseNitrate()
            .CopperEdta().ManganeseEdta().ZincEdta().IronEdta().IronDtpa().IronEddha();

    /// <summary>
    /// Finalizes the building process and returns the complete collection of fertilizers.
    /// </summary>
    /// <returns>A read-only list holding the complete set of fertilizers added to the builder.</returns>
    public IReadOnlyList<Fertilizer> Build() => [.. _selectedFertilizer];
}
