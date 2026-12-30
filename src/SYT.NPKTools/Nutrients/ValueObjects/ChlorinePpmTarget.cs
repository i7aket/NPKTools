namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the target concentration of chlorine (Cl) in parts per million.
/// </summary>
public sealed record ChlorinePpmTarget(double Value) : ElementFieldBase(Value);
