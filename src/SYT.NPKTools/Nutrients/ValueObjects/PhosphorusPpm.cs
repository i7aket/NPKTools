namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the measured concentration of phosphorus (P) in parts per million.
/// </summary>
public sealed record PhosphorusPpm(double Value) : ElementFieldBase(Value);
