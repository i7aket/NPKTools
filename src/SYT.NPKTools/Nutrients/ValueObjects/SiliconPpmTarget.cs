namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the target concentration of silicon (Si) in parts per million.
/// </summary>
public sealed record SiliconPpmTarget(double Value) : ElementFieldBase(Value);
