namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the measured concentration of sulfur (S) in parts per million.
/// </summary>
public sealed record SulfurPpm(double Value) : ElementFieldBase(Value);
