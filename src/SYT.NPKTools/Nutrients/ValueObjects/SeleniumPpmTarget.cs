namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the target concentration of selenium (Se) in parts per million.
/// </summary>
public sealed record SeleniumPpmTarget(double Value) : ElementFieldBase(Value);
