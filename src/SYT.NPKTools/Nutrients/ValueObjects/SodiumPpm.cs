namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the measured concentration of sodium (Na) in parts per million.
/// </summary>
public sealed record SodiumPpm(double Value) : ElementFieldBase(Value);
