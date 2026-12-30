namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the target concentration of copper (Cu) in parts per million.
/// </summary>
public sealed record CopperPpmTarget(double Value) : ElementFieldBase(Value);
