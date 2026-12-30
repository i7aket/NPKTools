using System.Globalization;
using SYT.NPKTools.Catalog;
using SYT.NPKTools.Concentrates;
using SYT.NPKTools.Fertilizers;
using SYT.NPKTools.Nutrients;
using SYT.NPKTools.Recipes;

namespace SYT.NPKTools.Blazor;

/// <summary>
/// Everything the page needs, and the whole calculation in one place.
/// </summary>
/// <remarks>
/// The components render this and raise events; none of them computes anything. Keeping the chain
/// here — water, target, salts, recipes, concentrate — means the order the steps depend on each other
/// is visible in one method rather than spread across the UI, which is what makes it possible to see
/// that the acid is dosed before the recipe is looked for, and that both count towards the target.
/// </remarks>
public sealed class CalculatorModel
{
    private readonly IPpmTargetParser _parser = NpkTools.CreateTargetParser();

    /// <summary>Opens on the starter target, the usual salts and osmosis water.</summary>
    /// <param name="catalog">The salts on offer, or null for the library's own.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when <see cref="FertilizerCatalog.Check"/> finds an error in <paramref name="catalog"/>.
    /// </exception>
    public CalculatorModel(IReadOnlyList<FertilizerDefinition>? catalog = null)
    {
        Offered = catalog ?? FertilizerCatalog.BuiltIn;

        IReadOnlyList<Fertilizer> salts;
        if (catalog is null)
        {
            salts = new FertilizerCollectionBuilder().All().Build();
        }
        else
        {
            salts = FertilizerCatalog.ToFertilizers(catalog);
            _usual = [.. UsualSalts, .. UsualOf(catalog)];
            _solubility = SolubilityOf(catalog);
        }

        _builtIns = [.. salts.OrderBy(f => f.Name.Value, StringComparer.Ordinal)];
        Selected = [.. _builtIns.Where(f => _usual.Contains(f.CatalogueId)).Select(f => f.Name.Value)];

        ChoosePreset(TargetPreset.Starter.Id);
    }

    /// <summary>
    /// What is ticked before anybody has chosen: the six ordinary macronutrient salts and one ordinary
    /// source of each micronutrient, by <see cref="Fertilizer.CatalogueId"/>. Everything else is on offer,
    /// unticked.
    /// </summary>
    /// <remarks>
    /// Left out are urea, which plants in hydroponics take up unreliably, and potassium chloride, which is nearly
    /// half chloride. Those are the grower's to add rather than ours, so <see cref="Advice"/> is limited to this
    /// list too. The calcium nitrate is the bag people own: a recipe
    /// worked out for the pure salt and weighed from the bag carries nearly a third more of its nitrogen.
    /// </remarks>
    private static readonly string[] UsualSalts =
    [
        "calcium-nitrate-greenhouse",
        "potassium-nitrate",
        "monopotassium-phosphate",
        "magnesium-sulfate",
        "potassium-sulfate",
        "magnesium-nitrate",
        "iron-edta",
        "manganese-sulfate",
        "zinc-sulfate",
        "copper-sulfate",
        "boric-acid",
        "sodium-molybdate",
    ];

    // What a site offers of its own is there to be used, save for the two things left out above. A salt of the library
    // is ticked or not as in any other calculator.
    private static IEnumerable<string> UsualOf(IReadOnlyList<FertilizerDefinition> catalog)
    {
        HashSet<int?> unwanted =
        [
            .. FertilizerCatalog.Check(catalog)
                .Where(problem => problem.Kind is FertilizerProblemKind.HasUrea or FertilizerProblemKind.HighChloride)
                .Select(problem => problem.Item),
        ];
        return catalog.Where((_, index) => !unwanted.Contains(index)).Select(salt => salt.Id)
            .Except(FertilizerCatalog.BuiltIn.Select(salt => salt.Id));
    }

    // The published figures go by the salt and not by its name: anybody can call a mix "Potassium Nitrate".
    private static SolubilityTable SolubilityOf(IReadOnlyList<FertilizerDefinition> catalog)
    {
        double? Published(string id) =>
            FertilizerCatalog.BuiltIn.FirstOrDefault(salt => salt.Id == id) is { } salt ? SolubilityTable.Default.Limit(salt.Name) : null;

        return new(catalog
            .Select(salt => (Name: salt.Name.Trim(), Limit: salt.SolubilityGPerL ?? Published(salt.Id)))
            .Where(salt => salt.Limit is not null)
            .Select(salt => KeyValuePair.Create(salt.Name, salt.Limit!.Value)));
    }

    private readonly string[] _usual = UsualSalts;
    private readonly SolubilityTable _solubility = SolubilityTable.Default;
    private readonly IReadOnlyList<Fertilizer> _builtIns;
    private readonly List<(FertilizerDefinition Label, Fertilizer Salt)> _own = [];

    // The shelf before the last removal or file, to go back to.
    private (IReadOnlyList<FertilizerDefinition> Own, HashSet<string> Ticked)? _before;

    /// <summary>Every salt on offer: the library's or the site's, then the grower's own.</summary>
    public IReadOnlyList<Fertilizer> Catalogue => [.. _builtIns, .. _own.Select(own => own.Salt)];

    /// <summary>The labels of the salts on offer from the start, without the grower's own.</summary>
    public IReadOnlyList<FertilizerDefinition> Offered { get; }

    /// <summary>The fertilizers the grower described themselves.</summary>
    public IReadOnlyList<FertilizerDefinition> Own => [.. _own.Select(own => own.Label)];

    /// <summary>
    /// Says what is wrong with a fertilizer of the grower's own and what is worth a second look, beside everything else
    /// on the shelf.
    /// </summary>
    /// <param name="own">The fertilizer. Its id does not matter.</param>
    /// <param name="replaces">The id of the one it is a new version of, or null.</param>
    /// <returns>The errors, then the warnings.</returns>
    public IReadOnlyList<FertilizerProblem> Check(FertilizerDefinition own, string? replaces = null)
    {
        ArgumentNullException.ThrowIfNull(own);

        return Identified(own, replaces).Check([.. Offered, .. Own.Where(other => other.Id != replaces)]);
    }

    /// <summary>
    /// Puts a fertilizer of the grower's own on the shelf, ticked, or a new version in the place of an old one.
    /// </summary>
    /// <param name="own">The fertilizer. It gets an id here.</param>
    /// <param name="replaces">The id of the one to replace, or null to add it.</param>
    /// <param name="problem">Why it was refused, or null on success.</param>
    /// <returns><see langword="true"/> when it is on the shelf.</returns>
    /// <remarks>
    /// A name already in use is refused rather than allowed to shadow. The shelf is keyed by name —
    /// <see cref="Selected"/> holds names, not references — so two salts sharing one would be ticked
    /// and unticked together, and one of them would ride silently into every recipe meant for the
    /// other.
    /// </remarks>
    public bool TryKeep(FertilizerDefinition own, string? replaces, out FertilizerProblem? problem)
    {
        ArgumentNullException.ThrowIfNull(own);

        problem = Check(own, replaces).FirstOrDefault(found => found.IsError);
        if (problem is not null)
        {
            return false;
        }

        own = Identified(own, replaces) with { Name = own.Name.Trim() };
        int at = _own.FindIndex(other => other.Label.Id == replaces);
        List<FertilizerDefinition> after = [.. Own];
        bool ticked = true;
        if (at < 0)
        {
            after.Add(own);
        }
        else
        {
            ticked = Selected.Contains(after[at].Name.Trim());
            after[at] = own;
        }

        problem = TooMuch(after);
        if (problem is not null)
        {
            return false;
        }

        _before = null;
        Shelve(after);
        if (ticked)
        {
            Selected.Add(own.Name);
        }

        return true;
    }

    /// <summary>Takes one of the grower's own fertilizers off the shelf. <see cref="Undo"/> brings it back.</summary>
    /// <param name="id">Its id. Unknown ones are ignored.</param>
    public void Remove(string id)
    {
        if (_own.Exists(own => own.Label.Id == id))
        {
            _before = (Own, [.. Selected]);
            Shelve([.. Own.Where(own => own.Id != id)]);
        }
    }

    /// <summary>Whether <see cref="Undo"/> has something to bring back.</summary>
    public bool CanUndo => _before is not null;

    /// <summary>
    /// Goes back to the grower's own fertilizers as they were before the last <see cref="Remove"/> or
    /// <see cref="Import"/>. What has been ticked or unticked since stays that way.
    /// </summary>
    public void Undo()
    {
        if (_before is not { } before)
        {
            return;
        }

        string[] back = [.. before.Own.Select(own => own.Name.Trim()).Except(Own.Select(own => own.Name.Trim()))];
        _before = null;
        Shelve(before.Own);
        Selected.UnionWith(back.Where(before.Ticked.Contains));
    }

    /// <summary>
    /// Works out what a file of fertilizers would change on the shelf, without changing it.
    /// </summary>
    /// <param name="file">What <see cref="FertilizerCatalog.Read"/> found, without an error.</param>
    /// <returns>What to show before asking.</returns>
    /// <remarks>
    /// The same id or the same name is the same bag, and the file has the newer version of it: people take a file from one
    /// device to another. That is why somebody has to agree first.
    /// </remarks>
    public OwnImport Preview(IReadOnlyList<FertilizerDefinition> file)
    {
        ArgumentNullException.ThrowIfNull(file);

        List<FertilizerDefinition> after = [.. Own];
        List<FertilizerDefinition> added = [], taken = [];
        List<(FertilizerDefinition, FertilizerDefinition)> replaced = [];
        int same = 0;
        foreach (FertilizerDefinition item in file)
        {
            if (Offered.Any(salt => salt.Id == item.Id && OwnFertilizers.AreSame(salt, item)))
            {
                same++;
                continue;
            }

            int[] old =
            [
                .. Enumerable.Range(0, after.Count).Where(index => !taken.Contains(after[index])
                    && (after[index].Id == item.Id || GoesBy(after[index], item.Name))),
            ];
            if (old.Length == 1 && OwnFertilizers.AreSame(after[old[0]], item))
            {
                same++;
                taken.Add(after[old[0]]);
                continue;
            }

            FertilizerDefinition[] gone = [.. old.Select(index => after[index])];
            int at = old.Length > 0 ? old[0] : after.Count;
            after.RemoveAll(gone.Contains);
            FertilizerDefinition arrived = OwnFertilizers.Free(item, [.. Offered, .. after]);
            after.Insert(at, arrived);
            taken.Add(arrived);
            replaced.AddRange(gone.Select(mine => (mine, arrived)));
            if (gone.Length == 0)
            {
                added.Add(arrived);
            }
        }

        return new(after, added, replaced, same, TooMuch(after));
    }

    /// <summary>
    /// Does what <see cref="Preview"/> says. What is new is ticked, and a new version is if the old one was.
    /// <see cref="Undo"/> takes it back.
    /// </summary>
    /// <param name="file">The same list.</param>
    /// <exception cref="ArgumentException">Thrown when there is a <see cref="OwnImport.Problem"/>.</exception>
    public void Import(IReadOnlyList<FertilizerDefinition> file)
    {
        OwnImport import = Preview(file);
        if (import.Problem is { } problem)
        {
            throw new ArgumentException(problem.Message, nameof(file));
        }

        FertilizerDefinition[] ticked =
        [
            .. import.Added,
            .. import.Replaced.Where(pair => Selected.Contains(pair.Mine.Name.Trim())).Select(pair => pair.InFile),
        ];
        _before = (Own, [.. Selected]);
        Shelve(import.After);
        Selected.UnionWith(ticked.Select(own => own.Name.Trim()));
    }

    /// <summary>
    /// Puts the grower's own fertilizers beside the ones that came with a setup. None of either is lost, and the ticks
    /// stay where they are.
    /// </summary>
    /// <param name="mine">The grower's own.</param>
    public void KeepBeside(IReadOnlyList<FertilizerDefinition> mine)
    {
        ArgumentNullException.ThrowIfNull(mine);

        CalculatorState state = Capture();
        state.Fertilizers = OwnFertilizers.Beside(mine, Own, out Dictionary<string, string> ids);
        ShelveAndTick(state.Fertilizers, [.. state.Salts!.Select(salt => ids.GetValueOrDefault(salt, salt))]);
    }

    private static bool GoesBy(FertilizerDefinition salt, string name) =>
        string.Equals(salt.Name.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase);

    // An id is for one composition: with another label it is another fertilizer, whatever it is called.
    private FertilizerDefinition Identified(FertilizerDefinition own, string? replaces)
    {
        FertilizerDefinition? old = Own.FirstOrDefault(other => other.Id == replaces);
        string id = old?.Label.SequenceEqual(own.Label) == true
            ? old.Id
            : OwnFertilizers.Free(own with { Id = OwnFertilizers.IdFor(own) }, [.. Offered, .. Own]).Id;
        return own with { Id = id };
    }

    private static FertilizerProblem? TooMuch(List<FertilizerDefinition> own)
    {
        if (own.Count > FertilizerCatalog.MaxItems)
        {
            return new(FertilizerProblemKind.TooManyItems, $"There are {own.Count} fertilizers, and {FertilizerCatalog.MaxItems} is the most.");
        }

        try
        {
            FertilizerCatalog.Write(own);
            return null;
        }
        catch (ArgumentException e)
        {
            return new(FertilizerProblemKind.FileTooLarge, e.Message);
        }
    }

    // Puts these on the shelf in the place of those that are there. A tick goes with its salt, and a new salt has none.
    private void Shelve(IReadOnlyList<FertilizerDefinition> own)
    {
        string[] before = [.. _own.Select(old => old.Salt.Name.Value)];
        _own.Clear();
        _own.AddRange(own.Select(label => (label, label.ToFertilizer())));
        Selected.ExceptWith(before.Except(_own.Select(now => now.Salt.Name.Value)));
    }

    // From a link, a file or storage, so nothing is taken for granted: what clashes with the salts on offer gets another
    // name, and what cannot be used or is over the limit is left out.
    private void ShelveAndTick(IReadOnlyList<FertilizerDefinition> fertilizers, List<string>? salts)
    {
        List<FertilizerDefinition> own = [];
        List<string> ticked = [];
        foreach (FertilizerDefinition one in fertilizers.Where(one => !one.Check().Any(problem => problem.IsError)))
        {
            FertilizerDefinition free = OwnFertilizers.Free(one, [.. Offered, .. own]);
            own.Add(free);
            if (salts?.Contains(one.Id) != false)
            {
                ticked.Add(free.Name.Trim());
            }
        }

        while (own.Count > 0 && TooMuch(own) is not null)
        {
            own.RemoveAt(own.Count - 1);
        }

        _before = null;
        Shelve(own);
        Selected.ExceptWith(own.Select(one => one.Name.Trim()));
        Selected.UnionWith(ticked.Intersect(own.Select(one => one.Name.Trim())));
    }

    /// <summary>Names of the salts the grower says they have.</summary>
    public HashSet<string> Selected { get; }

    /// <summary>The target, element by element, in ppm. Keyed by symbol, null for one that is left open.</summary>
    /// <remarks>
    /// Null and zero are two answers: null takes whatever comes along with the other elements, zero keeps every
    /// salt that carries the element out of the recipe.
    /// <para>
    /// The state, rather than a view of it. A number field cannot hold a malformed value, so the only
    /// way to reach a parse error is the string box — and an error there no longer destroys what is
    /// already entered.
    /// </para>
    /// </remarks>
    public Dictionary<string, double?> TargetFields { get; } =
        ElementGroups.All.ToDictionary(symbol => symbol, _ => (double?)null, StringComparer.Ordinal);

    /// <summary>The reservoir volume, in litres.</summary>
    public double Liters { get; set; } = 100;

    /// <summary>The steps a grower's scales can show, in grams.</summary>
    public static IReadOnlyList<double> ScaleSteps { get; } = [1, 0.1, 0.01, 0.001];

    /// <summary>The smallest step the grower's scales show, in grams. One of <see cref="ScaleSteps"/>.</summary>
    /// <remarks>
    /// Decides which salts are weighed for the reservoir and which come out of a <see cref="StockBottle"/>. A tenth
    /// of a gram until somebody says otherwise: a guess, on the side of offering a bottle too soon.
    /// </remarks>
    public double ScaleGrams { get; set; } = DefaultScaleGrams;

    internal const double DefaultScaleGrams = 0.1;

    /// <summary>
    /// The target as the parser accepts it — a projection of <see cref="TargetFields"/>.
    /// </summary>
    /// <remarks>
    /// Kept because it is the transport format: a link and a file both carry it, so a setup saved by
    /// any version stays readable. Setting it parses, and on failure records the error and leaves the
    /// fields as they were.
    /// </remarks>
    public string TargetText
    {
        get
        {
            IEnumerable<string> pairs = ElementGroups.All
                .Where(symbol => TargetFields[symbol] is not null)
                .Select(symbol => $"{symbol}={Format(TargetFields[symbol]!.Value)}");

            return string.Join(' ', pairs.Append($"L={Format(Liters)}"));
        }

        set
        {
            // A cleared reservoir is written as L=0, which the parser refuses, and a refusal loses the
            // whole target on the next reload. The rest of the string is still good, so it is read.
            // Compared as a whole pair: "Cl=0" ends almost the same way.
            const string NoVolume = "L=0";
            bool noVolume = value.Split(' ')[^1] == NoVolume;

            PpmTarget parsed;
            try
            {
                parsed = _parser.Parse(noVolume ? $"{value[..^NoVolume.Length]}L=1" : value);
                if (!double.IsFinite(parsed.Liters.Value) || !ElementGroups.All.All(symbol => double.IsFinite(ValueOf(parsed, symbol))))
                {
                    throw new FormatException("A target is out of range.");
                }
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or InvalidOperationException)
            {
                Error = ex.Message;
                ErrorKey = "error.target.unreadable";
                return;
            }

            Error = null;
            ErrorKey = null;
            Liters = noVolume ? 0 : parsed.Liters.Value;
            foreach (string symbol in ElementGroups.All)
            {
                TargetFields[symbol] = parsed.Unset.Contains(symbol) ? null : ValueOf(parsed, symbol);
            }
        }
    }

    private static string Format(double value) =>
        value.ToString("0.####", CultureInfo.InvariantCulture);

    /// <summary>The ready-made target the fields hold, or null when they hold anything else.</summary>
    /// <remarks>Read off the fields, so a link needs nothing new and an edited preset stops passing for one.</remarks>
    public TargetPreset? ChosenPreset => TargetPreset.All.FirstOrDefault(preset =>
    {
        PpmTarget target = _parser.Parse(preset.Elements);
        return ElementGroups.All.All(symbol =>
            TargetFields[symbol] == (target.Unset.Contains(symbol) ? null : ValueOf(target, symbol)));
    });

    /// <summary>Puts a ready-made target in the fields. The reservoir stays as it is.</summary>
    /// <param name="id">The preset's <see cref="TargetPreset.Id"/>. Unknown ones are ignored.</param>
    public void ChoosePreset(string? id)
    {
        if (TargetPreset.All.FirstOrDefault(preset => preset.Id == id) is { } chosen)
        {
            TargetText = $"{chosen.Elements} L={Format(Liters)}";
        }
    }

    // PpmTarget names its properties by symbol, so the symbol is the property name. WaterProfile is
    // the opposite — it spells the elements out — so the two are not interchangeable.
    private static double ValueOf(PpmTarget target, string symbol) => symbol switch
    {
        "N" => target.N.Value,
        "P" => target.P.Value,
        "K" => target.K.Value,
        "Ca" => target.Ca.Value,
        "Mg" => target.Mg.Value,
        "S" => target.S.Value,
        "Fe" => target.Fe.Value,
        "Cu" => target.Cu.Value,
        "Mn" => target.Mn.Value,
        "Zn" => target.Zn.Value,
        "B" => target.B.Value,
        "Mo" => target.Mo.Value,
        "Cl" => target.Cl.Value,
        "Si" => target.Si.Value,
        "Se" => target.Se.Value,
        "Na" => target.Na.Value,
        _ => 0,
    };

    /// <summary>The source-water analysis, in ppm. Keyed by element symbol.</summary>
    public Dictionary<string, double> Water { get; } = new()
    {
        ["N"] = 0,
        ["P"] = 0,
        ["K"] = 0,
        ["Ca"] = 0,
        ["Mg"] = 0,
        ["S"] = 0,
        ["Fe"] = 0,
        ["Cu"] = 0,
        ["Mn"] = 0,
        ["Zn"] = 0,
        ["B"] = 0,
        ["Mo"] = 0,
        ["Cl"] = 0,
        ["Si"] = 0,
        ["Se"] = 0,
        ["Na"] = 0,
    };

    /// <summary>Litres in each concentrate tank. Null means the caller does not want a concentrate.</summary>
    public double? ConcentrateLiters { get; set; } = 1;

    /// <summary>Whether two tanks this size hold more than the reservoir they are meant to go into.</summary>
    public bool ConcentrateTooLarge => ConcentrateLiters * 2 > Liters;

    /// <summary>How the source water is being described.</summary>
    public WaterInputMode Mode { get; set; } = WaterInputMode.Osmosis;

    /// <summary>The chosen water shape, by <see cref="WaterPreset.Id"/>.</summary>
    public string WaterPresetId { get; set; } = WaterPreset.CalciumBicarbonateModerate.Id;

    /// <summary>The meter reading, in whatever scale <see cref="WaterEcUnit"/> names.</summary>
    public double WaterEc { get; set; }

    /// <summary>The scale the meter reading is in.</summary>
    public EcUnit WaterEcUnit { get; set; } = EcUnit.MilliSiemensPerCm;

    /// <summary>General hardness in °dH, or null when not measured.</summary>
    public double? WaterGh { get; set; }

    /// <summary>Carbonate hardness in °dKH, or null when not measured.</summary>
    public double? WaterKh { get; set; }

    /// <summary>Whether the water is being acidified.</summary>
    public bool AcidEnabled { get; set; }

    /// <summary>The chosen acid, by <see cref="Nutrients.Acid.Id"/>, or null until the grower picks one.</summary>
    public string? AcidId { get; set; }

    /// <summary>
    /// The acid behind <see cref="AcidId"/>, or null when none is chosen or this version does not know it.
    /// </summary>
    /// <remarks>
    /// Never a stand-in. The dose is a volume of one particular bottle, and a guessed strength is a wrong dose.
    /// </remarks>
    public Acid? ChosenAcid => Nutrients.Acid.All.FirstOrDefault(a => a.Id == AcidId);

    /// <summary>
    /// The strength above which the EU keeps an acid from private persons, when this one is over it.
    /// </summary>
    /// <param name="acid">The acid.</param>
    /// <returns>The limit in percent by weight, or null when the acid is not restricted.</returns>
    /// <remarks>
    /// Regulation (EU) 2019/1148, Annex I, column 2: nitric acid 3% w/w, sulfuric acid 15% w/w. Read in the
    /// consolidated text of 11.07.2019. Phosphoric acid is not in the annex.
    /// </remarks>
    public static double? EuLimitPercent(Acid acid)
    {
        ArgumentNullException.ThrowIfNull(acid);

        return acid.Kind switch
        {
            AcidKind.Nitric when acid.PercentByWeight > 3 => 3,
            AcidKind.Sulfuric when acid.PercentByWeight > 15 => 15,
            _ => null,
        };
    }

    /// <summary>The pH to bring the solution to.</summary>
    public double TargetPh { get; set; } = 5.8;

    /// <summary>The pH of the untreated water.</summary>
    public double WaterPh { get; set; } = 7.6;

    /// <summary>The currently chosen shape, falling back to the default if the id is unknown.</summary>
    public WaterPreset Preset =>
        WaterPreset.All.FirstOrDefault(p => p.Id == WaterPresetId)
        ?? WaterPreset.CalciumBicarbonateModerate;

    /// <summary>
    /// Puts the chosen water type's own conductivity in the reading, unless a real one is there.
    /// </summary>
    /// <remarks>
    /// Picking a water type otherwise does nothing visible: the reading starts at zero, so the
    /// estimate is all zeros and the card sits dead until a number is typed. Seeding it makes the
    /// choice mean something immediately — here is what this class of water looks like — and the
    /// grower then corrects it to their own meter.
    /// <para>
    /// A reading the grower typed is never overwritten. The test is whether the current value is
    /// still some preset's nominal figure, which is exactly the case where nobody has typed anything.
    /// </para>
    /// </remarks>
    public void SeedReadingFromPreset()
    {
        if (WaterEc <= 0 || SuggestedBy is not null)
        {
            WaterEc = FromMicroSiemens(Preset.NominalMicroSiemensPerCm);
            _converted = null;
        }
    }

    // What a typed reading became on another scale, and the water it stood for. Rounded to whole ppm,
    // 0.47 mS/cm turns into 235, which is also what a preset suggests: the figure alone cannot tell.
    private (double Reading, double MicroSiemens)? _converted;

    // The preset whose nominal figure the reading still is, or null when somebody typed it.
    private WaterPreset? SuggestedBy =>
        WaterEc == _converted?.Reading ? null : WaterPreset.All.FirstOrDefault(p => IsNominal(p, WaterEc));

    private bool IsNominal(WaterPreset preset, double reading) =>
        Math.Abs(reading - FromMicroSiemens(preset.NominalMicroSiemensPerCm)) < 0.0005;

    /// <summary>
    /// Switches the meter's scale and rewrites the reading in it, so the water stays the same.
    /// </summary>
    /// <param name="unit">The new scale.</param>
    public void ChangeEcUnit(EcUnit unit)
    {
        // A suggested reading is converted from the preset rather than from its own rounded figure, so
        // that it is still recognised as a suggestion afterwards.
        WaterPreset? suggestedBy = SuggestedBy;
        double microSiemens = suggestedBy?.NominalMicroSiemensPerCm
            ?? (_converted is { } earlier && earlier.Reading == WaterEc
                ? earlier.MicroSiemens
                : WaterMicroSiemensPerCm);

        WaterEcUnit = unit;
        WaterEc = FromMicroSiemens(microSiemens);
        _converted = suggestedBy is null ? (WaterEc, microSiemens) : null;
    }

    // Three decimals of mS/cm, because a ppm reading converted to two would come back as another number.
    private double FromMicroSiemens(double microSiemens) => WaterEcUnit switch
    {
        EcUnit.MilliSiemensPerCm => Math.Round(microSiemens / 1000, 3),
        EcUnit.Ppm500 => Math.Round(microSiemens / 1000 * 500),
        EcUnit.Ppm700 => Math.Round(microSiemens / 1000 * 700),
        _ => 0,
    };

    /// <summary>The meter reading converted to µS/cm, whatever scale it was entered in.</summary>
    public double WaterMicroSiemensPerCm => WaterEcUnit switch
    {
        EcUnit.MilliSiemensPerCm => WaterEc * 1000,
        EcUnit.Ppm500 => WaterEc / 500 * 1000,
        EcUnit.Ppm700 => WaterEc / 700 * 1000,
        _ => 0,
    };

    // ---------------------------------------------------------------- results

    /// <summary>What went wrong, in English and for a developer, or null. The page shows <see cref="ErrorKey"/>.</summary>
    public string? Error { get; private set; }

    /// <summary>The target as it was read, or null when it could not be.</summary>
    public PpmTarget? Target { get; private set; }

    /// <summary>The source water, before any acid.</summary>
    public WaterProfile WaterProfile { get; private set; } = WaterProfile.Pure;

    /// <summary>The alkalinity of the source water, in meq/L.</summary>
    public double Alkalinity { get; private set; }

    /// <summary>The conductivity of the source water, or null before the first calculation.</summary>
    public ConductivityEstimate? WaterConductivity { get; private set; }

    /// <summary>The inferred analysis, or null when the water was not estimated.</summary>
    public WaterEstimate? WaterEstimate { get; private set; }

    /// <summary>
    /// Which failure this is, as a translation key, or null when there is none.
    /// </summary>
    /// <remarks>
    /// Named rather than described, because the library's exception text is written for developers and
    /// exists only in English. A grower needs a sentence they can act on, in their own language, so the
    /// app names the condition and writes its own. <see cref="UncoveredElements"/> carries the detail
    /// the message needs to name.
    /// </remarks>
    public string? ErrorKey { get; private set; }

    /// <summary>The acid plan, or null when no acid is needed or wanted.</summary>
    public AcidPlan? Acid { get; private set; }

    /// <summary>What the water, and the acid if any, holds more of than the target asks for.</summary>
    public IReadOnlyList<RecipeElement> Excesses { get; private set; } = [];

    /// <summary>What the water and the acid alone hold more of than is safe, whatever is mixed in.</summary>
    public IReadOnlyList<LimitWarning> WaterWarnings { get; private set; } = [];

    /// <summary>The elements the water leaves short of the target that no ticked salt supplies.</summary>
    public IReadOnlyList<string> UncoveredElements { get; private set; } = [];

    /// <summary>The elements the ticked salts carry too little of. See <see cref="RecipeResult.OutOfReach"/>.</summary>
    public IReadOnlyList<string> OutOfReach { get; private set; } = [];

    /// <summary>
    /// The recipe to mix, first, then the other exact ones. Empty when there is none.
    /// </summary>
    public IReadOnlyList<RecipeView> Recipes { get; private set; } = [];

    /// <summary>The one salt to buy that would help most, or null when the recipe is exact or no single salt does.</summary>
    public SaltAdvice? Advice { get; private set; }

    /// <summary>
    /// Whether there is no recipe because the water already supplies everything the target asks for,
    /// micronutrients included. False when the target asks for nothing.
    /// </summary>
    public bool NothingToAdd { get; private set; }

    /// <summary>Whether the target asks for no element at all.</summary>
    public bool TargetIsEmpty => TargetFields.Values.All(ppm => ppm is null or <= 0);

    /// <summary>Whether <see cref="Recalculate"/> has run at least once.</summary>
    public bool HasRun { get; private set; }

    /// <summary>
    /// Raised after every <see cref="Recalculate"/>, so a panel that shows a result can redraw.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Necessary, not decorative. Blazor skips re-rendering a child component whose parameters have not
    /// changed, and these panels take one parameter — an <c>EventCallback</c> to the same method
    /// on the same page, which compares equal on every pass. So a panel only ever redrew when it
    /// handled the event itself: editing the water updated the water card and left the acidification
    /// card showing what it had computed at startup, which for a page that opens on osmosis meant
    /// nothing at all.
    /// </para>
    /// <para>
    /// The page cannot fix this from its side — it re-renders, and the children are skipped anyway. So
    /// the model says when it has changed and each panel listens, the same arrangement the language
    /// picker already uses.
    /// </para>
    /// </remarks>
    public event Action? Changed;

    /// <summary>
    /// Runs the whole chain, then announces it. Never throws for bad input — a malformed target lands
    /// in <see cref="Error"/>, because a calculator that crashes on a typo is unusable.
    /// </summary>
    public void Recalculate()
    {
        try
        {
            Run();
        }
        finally
        {
            // In a finally because a stale screen is worse than a lost calculation: if Run ever does
            // throw, the panels should still be told to redraw from whatever state it left behind.
            Changed?.Invoke();
        }
    }

    private void Run()
    {
        HasRun = true;
        Error = null;
        ErrorKey = null;
        NothingToAdd = false;
        Recipes = [];
        Advice = null;
        Excesses = [];
        WaterWarnings = [];
        UncoveredElements = [];
        OutOfReach = [];

        WaterProfile = BuildWater();
        Alkalinity = WaterProfile.EstimatedAlkalinity();
        WaterConductivity = WaterProfile.EstimateConductivity();

        Acid = null;

        // Asked for by name rather than left to the parser: nothing is wrong with the target, and the
        // acid dose below cannot be worked out without a volume either.
        if (Liters <= 0)
        {
            Error = "No reservoir volume.";
            ErrorKey = "error.target.litres";
            Target = null;
            return;
        }

        if (AcidEnabled && Alkalinity > 0 && ChosenAcid is { } acid)
        {
            Acid = AcidDose.Calculate(Alkalinity, WaterPh, TargetPh, acid, Liters);
        }

        PpmTarget target;
        try
        {
            target = _parser.Parse(TargetText);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or InvalidOperationException)
        {
            Error = ex.Message;
            ErrorKey = "error.target.unreadable";
            Target = null;
            return;
        }

        Target = target;

        Fertilizer[] shelf = [.. Catalogue.Where(f => Selected.Contains(f.Name.Value))];
        if (shelf.Length == 0)
        {
            Error = "No salts selected. Tick at least one.";
            ErrorKey = "error.shelf.empty";
            return;
        }

        RecipeRequest request = new() { Target = target, Fertilizers = shelf, Water = WaterProfile, Acid = Acid };
        RecipeResult found = RecipeFinder.Find(request);

        Excesses = [.. found.InWater.Where(e => e.Target is { } asked && e.Actual > asked * (1 + Recipe.ExactTolerance))];
        WaterWarnings = found.WaterWarnings;
        UncoveredElements = found.Unsupplied;
        OutOfReach = found.OutOfReach;
        NothingToAdd = found.Outcome == RecipeOutcome.NothingToAdd && !TargetIsEmpty;
        Recipes = [.. found.Recipes.Select(Describe)];

        if (found.Outcome != RecipeOutcome.NothingToAdd && !IsExact(found))
        {
            Advice = FindAdvice(request, found);
        }

        if (found.Outcome == RecipeOutcome.Impossible)
        {
            bool uncovered = UncoveredElements.Count > 0;
            Error = uncovered
                ? $"No recipe: nothing on the shelf supplies {string.Join(", ", UncoveredElements)}."
                : "No recipe. The selected salts cannot bring the solution closer to this target.";
            ErrorKey = uncovered ? "error.recipe.uncovered" : "error.recipe.unreachable";
        }
    }

    private static bool IsExact(RecipeResult result) =>
        result.Recipes is [{ Status: RecipeStatus.Exact }, ..];

    /// <summary>
    /// Tries the usual salts that are not ticked, one at a time, and names the one that helps most.
    /// </summary>
    private SaltAdvice? FindAdvice(RecipeRequest request, RecipeResult found)
    {
        // Whatever is missing altogether counts first: with two micronutrients missing the largest miss stays at
        // 100 % whichever of the two is bought.
        static (int Unsupplied, double Miss) Score(RecipeResult result) => (
            result.Unsupplied.Count,
            IsExact(result) ? 0 : result.Recipes.Count > 0 ? result.Recipes[0].WorstDeviation : double.PositiveInfinity);

        (SaltAdvice Advice, (int Unsupplied, double Miss) Score)? best = _builtIns
            .Where(salt => _usual.Contains(salt.CatalogueId) && !Selected.Contains(salt.Name.Value))
            .OrderBy(salt => Array.IndexOf(_usual, salt.CatalogueId))
            .Select(salt => (Salt: salt, Result: RecipeFinder.Find(request with { Fertilizers = [.. request.Fertilizers, salt] })))
            .Select(tried => ((SaltAdvice, (int, double))?)(new SaltAdvice(tried.Salt, IsExact(tried.Result)), Score(tried.Result)))
            .MinBy(tried => tried!.Value.Item2);

        (int unsupplied, double miss) = Score(found);
        return best is { } tip && (tip.Score.Unsupplied < unsupplied || tip.Score.Miss < miss - WorthBuying) ? tip.Advice : null;
    }

    /// <summary>
    /// How much smaller the largest miss has to get for a salt to be worth buying: one percent of the target. A
    /// guideline without a source.
    /// </summary>
    private const double WorthBuying = 0.01;

    /// <summary>
    /// Names of the salts on offer from the start, the library's or the site's, without the grower's.
    /// </summary>
    public IReadOnlyList<string> BuiltInNames => [.. _builtIns.Select(f => f.Name.Value)];

    /// <summary>
    /// Whether the setup on screen came from a link while this browser remembers a different one.
    /// </summary>
    /// <remarks>
    /// While it is true the page must not write to local storage: the setup remembered there is the
    /// grower's own, and opening somebody else's link is not a decision to give it up.
    /// </remarks>
    public bool IsSharedLink { get; set; }

    // What earlier versions stored on a first visit with nothing touched by anybody: the whole catalogue
    // ticked, and then the usual salts with pure calcium nitrate, before the bag was on offer.
    private static readonly string[] OldStartScreens =
    [
        "v=2&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20S%3D65%20L%3D100&n=34&c=1"
        + "&wm=Osmosis&wp=CalciumBicarbonateModerate&we=0&wu=MilliSiemensPerCm&ay=Nitric60&ap=5.8&aw=7.6",
        "v=2&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20L%3D100"
        + "&n=34&x=0.1.2.4.5.7.9.11.12.13.14.17.19.20.21.22.26.28.29.30.31.32&c=1"
        + "&wm=Osmosis&wp=CalciumBicarbonateModerate&we=0&wu=MilliSiemensPerCm&ap=5.8&aw=7.6",
    ];

    /// <summary>
    /// Opens what the address and this browser carry, and works out whose setup it is.
    /// </summary>
    /// <param name="fragment">The address fragment, with or without a leading <c>#</c>.</param>
    /// <param name="saved">The setup this browser remembers, or null when there is none.</param>
    /// <param name="mine">
    /// The grower's own fertilizers, for when there is no setup to have them in. One that is remembered has them.
    /// </param>
    /// <returns>False when part of the link could not be read, so the setup needs checking.</returns>
    /// <remarks>
    /// The link wins, because someone opening a shared address expects to see that setup. When it says
    /// the same as the remembered one it is an ordinary reload, and the remembered copy is used.
    /// </remarks>
    public bool Open(string? fragment, CalculatorState? saved, IReadOnlyList<FertilizerDefinition>? mine = null)
    {
        (CalculatorState? link, bool saltsUsable) = CalculatorState.FromFragment(fragment);
        string? opened = link?.ToFragment();
        string? draft = saved?.ToFragment();

        // Nobody chose that shelf, so there is no draft in it to keep. A tab reloaded on it says the same.
        // Only a draft an earlier version wrote, by name: the same ticks saved since are somebody's choice.
        if (saved?.Salts?.Any(salt => LegacyCatalogue.ToId(salt) != salt) == true &&
            OldStartScreens.Any(old => CalculatorState.FromFragment(old).State!.ToFragment() == draft))
        {
            saved = null;
            link = opened == draft ? null : link;
        }

        IsSharedLink = link is not null && saved is not null && opened != draft && opened != saved.Replaces;

        if ((IsSharedLink ? link : saved ?? link) is { } state)
        {
            saltsUsable &= Apply(state);
        }

        if (saved is null && mine is { Count: > 0 })
        {
            KeepBeside(mine);
        }

        return saltsUsable || !(IsSharedLink || saved is null);
    }

    /// <summary>Takes a snapshot of everything the person entered.</summary>
    public CalculatorState Capture() => new()
    {
        Target = TargetText,
        Water = new Dictionary<string, double>(Water, StringComparer.Ordinal),
        Salts = [.. Catalogue.Where(f => Selected.Contains(f.Name.Value)).Select(f => f.CatalogueId ?? f.Name.Value)],
        ConcentrateLiters = ConcentrateLiters,
        ScaleGrams = ScaleGrams == DefaultScaleGrams ? null : ScaleGrams,
        WaterMode = Mode.ToString(),
        WaterPresetId = WaterPresetId,
        WaterEc = WaterEc,
        WaterEcUnit = WaterEcUnit.ToString(),
        WaterGh = WaterGh,
        WaterKh = WaterKh,
        AcidEnabled = AcidEnabled,
        AcidId = AcidId,
        TargetPh = TargetPh,
        WaterPh = WaterPh,
        Fertilizers = Own,
    };

    /// <summary>
    /// Applies a snapshot, ignoring anything it does not carry.
    /// </summary>
    /// <param name="state">The snapshot.</param>
    /// <returns>False when a salt that is ticked in it is not on the shelf now, so that the recipe is another one.</returns>
    /// <remarks>
    /// Deliberately tolerant. A snapshot may come from an older version, a hand-edited file or a link
    /// someone truncated in a chat window, and the useful behaviour is to take what is readable rather
    /// than reject the lot. Unknown element keys and unknown salt names are dropped rather than added,
    /// so a stale file cannot introduce a salt the library no longer has.
    /// </remarks>
    public bool Apply(CalculatorState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (!string.IsNullOrWhiteSpace(state.Target))
        {
            TargetText = state.Target;
        }

        foreach (string element in Water.Keys.ToList())
        {
            Water[element] = state.Water.TryGetValue(element, out double value) && value >= 0 ? value : 0;
        }

        // Null means the file says nothing about salts. An empty list is a shelf with nothing on it.
        HashSet<string>? ids = state.Salts?.Select(LegacyCatalogue.ToId).ToHashSet(StringComparer.Ordinal);
        if (ids is not null)
        {
            Selected.Clear();
            Selected.UnionWith(_builtIns.Where(f => ids.Contains(f.CatalogueId!)).Select(f => f.Name.Value));
        }

        ShelveAndTick(state.Fertilizers, state.Salts);

        ConcentrateLiters = state.ConcentrateLiters;
        ScaleGrams = state.ScaleGrams is { } step && ScaleSteps.Contains(step) ? step : DefaultScaleGrams;

        // Version 1 carried no mode. What the link itself says is the only honest inference: water
        // values mean somebody typed an analysis, and no water values mean they used osmosis.
        Mode = Enum.TryParse(state.WaterMode, out WaterInputMode mode)
            ? mode
            : Water.Values.Any(value => value > 0) ? WaterInputMode.Analysis : WaterInputMode.Osmosis;

        // An unknown preset is dropped rather than accepted, the same way an unknown salt name is: a stale
        // file must not introduce something this version does not have.
        if (state.WaterPresetId is not null && WaterPreset.All.Any(p => p.Id == state.WaterPresetId))
        {
            WaterPresetId = state.WaterPresetId;
        }

        WaterEc = state.WaterEc ?? 0;
        WaterEcUnit = Enum.TryParse(state.WaterEcUnit, out EcUnit unit) ? unit : EcUnit.MilliSiemensPerCm;
        WaterGh = state.WaterGh;
        WaterKh = state.WaterKh;

        AcidEnabled = state.AcidEnabled ?? false;

        // An acid that is not in use is not a choice: every link and file written before this version names
        // nitric 60%, picked or not. An unknown one is no acid at all, never the one that was here before.
        AcidId = AcidEnabled ? state.AcidId : null;
        AcidId = ChosenAcid?.Id;

        TargetPh = state.TargetPh ?? 5.8;
        WaterPh = state.WaterPh ?? 7.6;

        return ids is null || ids.Count == Selected.Count;
    }

    private WaterProfile BuildWater()
    {
        WaterEstimate = null;

        switch (Mode)
        {
            case WaterInputMode.Osmosis:
                return WaterProfile.Pure;

            case WaterInputMode.Conductivity:
            case WaterInputMode.ConductivityWithTests:
                // Drop tests are read only in the mode that shows them. Values left behind by a
                // previous mode would otherwise silently constrain an estimate nobody asked them to.
                bool withTests = Mode == WaterInputMode.ConductivityWithTests;
                WaterPreset preset = WaterPreset.All.FirstOrDefault(p => p.Id == WaterPresetId)
                    ?? WaterPreset.CalciumBicarbonateModerate;

                WaterEstimate = WaterEstimator.Estimate(
                    preset,
                    WaterMicroSiemensPerCm,
                    withTests ? WaterGh : null,
                    withTests ? WaterKh : null);

                return WaterEstimate.Profile;

            default:
                WaterProfileBuilder builder = new();
                builder.AddNitrate(Water["N"]).AddP(Water["P"]).AddK(Water["K"])
                    .AddCa(Water["Ca"]).AddMg(Water["Mg"]).AddS(Water["S"])
                    .AddFe(Water["Fe"]).AddCu(Water["Cu"]).AddMn(Water["Mn"]).AddZn(Water["Zn"])
                    .AddB(Water["B"]).AddMo(Water["Mo"]).AddCl(Water["Cl"]).AddSi(Water["Si"])
                    .AddSe(Water["Se"]).AddNa(Water["Na"]);
                return builder.Build();
        }
    }

    // The published figures plus whatever the grower copied off their own bags.
    private SolubilityTable Solubility() => Own
        .Where(own => own.SolubilityGPerL is not null)
        .Aggregate(
            _solubility,
            (table, own) => table.With(own.Name.Trim(), own.SolubilityGPerL!.Value));

    private RecipeView Describe(Recipe recipe)
    {
        ConcentratePlan? plan = null;
        if (ConcentrateLiters is > 0 && !ConcentrateTooLarge)
        {
            plan = recipe.Mix.AsConcentrate(ConcentrateLiters.Value, Solubility());
        }

        return new RecipeView(
            recipe,
            recipe.InTank.Ratios(),
            recipe.InTank.IonBalance(),
            recipe.InTank.EstimateConductivity(Acid?.RemainingBicarbonate ?? Alkalinity),
            plan,
            ScaleGrams);
    }
}

/// <summary>
/// The one salt to add to the shelf.
/// </summary>
/// <param name="Salt">The salt.</param>
/// <param name="MakesExact">Whether the target is then met exactly, rather than only more closely.</param>
public sealed record SaltAdvice(Fertilizer Salt, bool MakesExact);

/// <summary>
/// What a file of fertilizers would change. See <see cref="CalculatorModel.Preview"/>.
/// </summary>
/// <param name="After">The grower's own fertilizers with the file taken over.</param>
/// <param name="Added">Those of the file that are new.</param>
/// <param name="Replaced">The grower's own that would make way for another version, and that version.</param>
/// <param name="Same">How many are there already, just as they are in the file.</param>
/// <param name="Problem">Why it cannot be done, or null.</param>
public sealed record OwnImport(
    IReadOnlyList<FertilizerDefinition> After,
    IReadOnlyList<FertilizerDefinition> Added,
    IReadOnlyList<(FertilizerDefinition Mine, FertilizerDefinition InFile)> Replaced,
    int Same,
    FertilizerProblem? Problem);
