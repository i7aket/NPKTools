namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the target concentration of molybdenum (Mo) in parts per million.
/// </summary>
public sealed record MolybdenumPpmTarget(double Value) : ElementFieldBase(Value);
