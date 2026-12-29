using SYT.NPKTools.Fertilizers;

namespace SYT.NPKTools.Catalog;

/// <summary>
/// Whether a fertilizer is weighed out dry or poured.
/// </summary>
public enum FertilizerKind
{
    /// <summary>A powder, crystals or granules.</summary>
    Solid,

    /// <summary>A liquid. Its figures are in percent by weight all the same.</summary>
    Liquid,
}

/// <summary>
/// A fertilizer as its label describes it: what is typed in, stored and sent.
/// </summary>
/// <remarks>
/// <para>
/// It keeps the figures of the label, oxides included, so that anybody can compare it with the bag.
/// <see cref="ToFertilizer"/> works out the elements and gives the <see cref="Fertilizer"/> that the search takes.
/// </para>
/// <para>
/// A wrong figure is not refused here, so that a form can hold what has been typed so far. <see cref="Check"/> says what is
/// wrong. <see cref="FertilizerCatalog"/> reads and writes whole lists, in the format of <c>docs/fertilizer-format.md</c>.
/// </para>
/// </remarks>
public sealed record FertilizerDefinition
{
    /// <summary>
    /// Gets the permanent id, which links and saved recipes hold on to: lower-case Latin letters and digits, with single
    /// hyphens between them, 80 characters at most.
    /// </summary>
    /// <remarks>
    /// Never change it, and never give it to another composition. An id of <see cref="FertilizerCatalog.BuiltIn"/> is only
    /// for the same composition.
    /// </remarks>
    public required string Id { get; init; }

    /// <summary>Gets the name to show. No two on a list may share one, whatever the case of the letters.</summary>
    public required string Name { get; init; }

    /// <summary>Gets who makes it, or null.</summary>
    public string? Brand { get; init; }

    /// <summary>Gets the country this label is from, as a two-letter code such as <c>DE</c>, or null. Not checked.</summary>
    public string? Country { get; init; }

    /// <summary>Gets whether it is a solid, which it is unless set, or a liquid.</summary>
    public FertilizerKind Kind { get; init; }

    /// <summary>Gets the density in kg/L, or null. Recipes are in grams, and it takes this to turn them into millilitres.</summary>
    public double? DensityKgPerL { get; init; }

    /// <summary>Gets the figures of the label.</summary>
    public required IReadOnlyList<LabelLine> Label { get; init; }

    /// <summary>Gets the chemical formula, or null for a blend. It is compared with the label and never replaces it.</summary>
    public string? Formula { get; init; }

    /// <summary>Gets how many grams dissolve in a litre of water at 20 °C, or null when that is not known.</summary>
    public double? SolubilityGPerL { get; init; }

    /// <summary>
    /// Gets the concentrate tank, or null to have it chosen by composition. <see cref="ConcentrateType.None"/> becomes null.
    /// </summary>
    public ConcentrateType? Tank { get; init => field = value is ConcentrateType.None ? null : value; }

    /// <summary>
    /// Gets where the figures are from, as text or a web address, or null.
    /// </summary>
    /// <remarks>
    /// It can come from somebody else's file. Before making a link of it, see that it starts with <c>https://</c>.
    /// </remarks>
    public string? Source { get; init; }

    /// <summary>Gets the day the figures were compared with that source, or null.</summary>
    public DateOnly? CheckedOn { get; init; }

    /// <summary>
    /// Says what is wrong with this fertilizer and what is worth a second look.
    /// </summary>
    /// <param name="others">
    /// The other fertilizers on the same list, without this one, to find a name, an id or a composition that is there already.
    /// </param>
    /// <returns>The errors, then the warnings. Empty when there is nothing to say.</returns>
    public IReadOnlyList<FertilizerProblem> Check(IEnumerable<FertilizerDefinition>? others = null) =>
        new FertilizerCheck(this).Against([.. (others ?? []).Select(other => new FertilizerCheck(other))]);

    /// <summary>
    /// Turns the label into a <see cref="Fertilizer"/>, with the oxides worked out as elements.
    /// </summary>
    /// <returns>The fertilizer, with <see cref="Id"/> as its <see cref="Fertilizer.CatalogueId"/>.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <see cref="Check"/> finds an error.</exception>
    public Fertilizer ToFertilizer()
    {
        FertilizerCheck check = new(this);
        if (check.Against([]).FirstOrDefault(problem => problem.IsError) is { } error)
        {
            throw new InvalidOperationException($"'{Name}' cannot be used. {error.Message}");
        }

        FertilizerBuilder builder = new FertilizerBuilder()
            .AddCatalogueId(Id)
            .AddName(Name.Trim())
            .AddFormula(string.IsNullOrWhiteSpace(Formula) ? "—" : Formula.Trim())
            .AddType(Tank ?? ConcentrateType.None);

        // Two agents of one metal can share a form, and a builder takes each only once.
        foreach (var form in check.Elements.GroupBy(part => NutrientForm.Of(part.Key.Nutrient, part.Key.Chelate)!))
        {
            form.Key.Write(builder, form.Sum(part => part.Value));
        }

        return builder.Build();
    }
}
