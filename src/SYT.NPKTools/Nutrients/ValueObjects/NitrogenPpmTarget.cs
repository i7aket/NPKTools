namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the target concentration of nitrogen (N) in parts per million.
/// </summary>
public sealed record NitrogenPpmTarget(double Value) : ElementFieldBase(Value);
