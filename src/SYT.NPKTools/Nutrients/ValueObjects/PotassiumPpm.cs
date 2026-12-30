namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the measured concentration of potassium (K) in parts per million.
/// </summary>
public sealed record PotassiumPpm(double Value) : ElementFieldBase(Value);
