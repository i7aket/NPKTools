namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the measured concentration of boron (B) in parts per million.
/// </summary>
public sealed record BoronPpm(double Value) : ElementFieldBase(Value);
