namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the measured concentration of manganese (Mn) in parts per million.
/// </summary>
public sealed record ManganesePpm(double Value) : ElementFieldBase(Value);
