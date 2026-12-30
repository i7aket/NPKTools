namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the measured concentration of molybdenum (Mo) in parts per million.
/// </summary>
public sealed record MolybdenumPpm(double Value) : ElementFieldBase(Value);
