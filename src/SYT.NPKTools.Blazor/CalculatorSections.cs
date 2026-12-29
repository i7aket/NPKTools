namespace SYT.NPKTools.Blazor;

/// <summary>
/// The parts of the calculator a page can leave out. The target, the salts and the recipe are always there.
/// </summary>
/// <remarks>
/// Leaving a part out hides it and changes no figure. So water or acid that is in use, from
/// <see cref="NpkCalculator.InitialState"/> or a link, is shown all the same: out of sight it would change the
/// recipe without a word.
/// </remarks>
[Flags]
public enum CalculatorSections
{
    /// <summary>The target, the salts and the recipe alone, for pure water.</summary>
    None = 0,

    /// <summary>What is in the source water.</summary>
    Water = 1,

    /// <summary>Acid against the alkalinity of the water. Shown only when the water has any.</summary>
    Acid = 2,

    /// <summary>The recipe as two concentrate tanks.</summary>
    Concentrate = 4,

    /// <summary>Everything.</summary>
    All = Water | Acid | Concentrate,
}
