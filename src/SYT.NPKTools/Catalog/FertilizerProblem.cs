using SYT.NPKTools.Fertilizers;

namespace SYT.NPKTools.Catalog;

/// <summary>
/// What is wrong with a fertilizer or a file of them, or worth a second look.
/// </summary>
/// <remarks>
/// Named, so that an application can write the sentence in the reader's language.
/// </remarks>
public enum FertilizerProblemKind
{
    /// <summary>The text is not JSON, or a field is missing, unknown, there twice, of the wrong type or not one of its words.</summary>
    FileUnreadable,

    /// <summary>It is JSON, but not a list of fertilizers.</summary>
    FileOfAnotherKind,

    /// <summary>The file has a version this library does not know yet.</summary>
    FileTooNew,

    /// <summary>The file is over <see cref="FertilizerCatalog.MaxBytes"/>.</summary>
    FileTooLarge,

    /// <summary>There are more than <see cref="FertilizerCatalog.MaxItems"/> fertilizers.</summary>
    TooManyItems,

    /// <summary>The id is empty, too long or has something other than a–z, 0–9 and single hyphens in it.</summary>
    IdInvalid,

    /// <summary>Another fertilizer on the list has the same id.</summary>
    IdRepeated,

    /// <summary>A built-in salt has this id, and its composition is another one.</summary>
    IdOfBuiltIn,

    /// <summary>There is no name.</summary>
    NameMissing,

    /// <summary>Another fertilizer on the list has the same name.</summary>
    NameRepeated,

    /// <summary>Nothing on the label is more than zero.</summary>
    NoNutrients,

    /// <summary>The label has something other than <see cref="LabelLine.Nutrients"/>.</summary>
    NutrientUnknown,

    /// <summary>The chelating agent is not one of <see cref="LabelLine.Chelates"/>, or the nutrient is not a metal that has one.</summary>
    ChelateUnknown,

    /// <summary>The figure is said to be of an oxide, and the nutrient is only declared as the element.</summary>
    NoOxideForm,

    /// <summary>A figure is below 0, above 100 or not a number.</summary>
    PercentOutOfRange,

    /// <summary>The label has the same nutrient twice, with the same chelating agent or none.</summary>
    NutrientRepeated,

    /// <summary>The figures, as elements, come to more than 100%.</summary>
    TotalOver100,

    /// <summary>The formula cannot be read or is longer than <see cref="ChemicalFormula.MaxLength"/>.</summary>
    FormulaUnreadable,

    /// <summary>The density is not a number above zero.</summary>
    DensityOutOfRange,

    /// <summary>The solubility is not a number above zero.</summary>
    SolubilityOutOfRange,

    /// <summary>
    /// The kind, the tank or the basis of a figure is a number its enumeration has no name for. Only code can do that: in a
    /// file it is <see cref="FileUnreadable"/>.
    /// </summary>
    ValueUnknown,

    /// <summary>A warning: another fertilizer on the list has the same composition, and a recipe takes one of the two.</summary>
    SameComposition,

    /// <summary>A warning: more phosphorus or potassium than a dry salt has, so the figure is probably of the oxide.</summary>
    LooksLikeOxide,

    /// <summary>
    /// A warning: a metal is there both without a chelating agent and with one, and the first may be the total that
    /// includes the second.
    /// </summary>
    ChelateInTotal,

    /// <summary>A warning: the label and the formula are more than half a percentage point apart.</summary>
    FormulaDisagrees,

    /// <summary>A warning: there is urea in it, which plants in hydroponics take up unreliably.</summary>
    HasUrea,

    /// <summary>A warning: 3% of it or more is chloride.</summary>
    HighChloride,

    /// <summary>A warning: a liquid without a density, so its grams cannot be turned into millilitres.</summary>
    DensityMissing,

    /// <summary>A warning: how much of it dissolves is not known, so a concentrate with it cannot be checked.</summary>
    SolubilityMissing,
}

/// <summary>
/// One thing found by <see cref="FertilizerDefinition.Check"/> or <see cref="FertilizerCatalog"/>.
/// </summary>
/// <param name="Kind">Which problem it is.</param>
/// <param name="Message">English prose, for a developer.</param>
/// <param name="Value">
/// What it is about, for the kinds that can name it: the nutrients, separated by commas, the other fertilizer's name, the
/// property, the place in the file.
/// </param>
/// <param name="Item">Which fertilizer of a list it is about, counting from zero, or null.</param>
public sealed record FertilizerProblem(FertilizerProblemKind Kind, string Message, string? Value = null, int? Item = null)
{
    /// <summary>Gets whether the fertilizer, or the file, cannot be used like this. Otherwise it is a warning.</summary>
    public bool IsError => Kind is not (
        FertilizerProblemKind.SameComposition or
        FertilizerProblemKind.LooksLikeOxide or
        FertilizerProblemKind.ChelateInTotal or
        FertilizerProblemKind.FormulaDisagrees or
        FertilizerProblemKind.HasUrea or
        FertilizerProblemKind.HighChloride or
        FertilizerProblemKind.DensityMissing or
        FertilizerProblemKind.SolubilityMissing);
}
