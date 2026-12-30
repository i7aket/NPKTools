namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the target concentration of manganese (Mn) in parts per million.
/// </summary>
public sealed record ManganesePpmTarget(double Value) : ElementFieldBase(Value);
