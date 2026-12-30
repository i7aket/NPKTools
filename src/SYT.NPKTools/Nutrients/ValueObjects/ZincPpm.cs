namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the measured concentration of zinc (Zn) in parts per million.
/// </summary>
public sealed record ZincPpm(double Value) : ElementFieldBase(Value);
