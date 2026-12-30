namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the measured concentration of magnesium (Mg) in parts per million.
/// </summary>
public sealed record MagnesiumPpm(double Value) : ElementFieldBase(Value);
