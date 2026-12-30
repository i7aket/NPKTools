namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the measured concentration of calcium (Ca) in parts per million.
/// </summary>
public sealed record CalciumPpm(double Value) : ElementFieldBase(Value);
