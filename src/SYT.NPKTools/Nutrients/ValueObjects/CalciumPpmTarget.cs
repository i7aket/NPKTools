namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the target concentration of calcium (Ca) in parts per million.
/// </summary>
public sealed record CalciumPpmTarget(double Value) : ElementFieldBase(Value);
