namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the measured concentration of copper (Cu) in parts per million.
/// </summary>
public sealed record CopperPpm(double Value) : ElementFieldBase(Value);
