namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the target concentration of magnesium (Mg) in parts per million.
/// </summary>
public sealed record MagnesiumPpmTarget(double Value) : ElementFieldBase(Value);
