namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the measured concentration of silicon (Si) in parts per million.
/// </summary>
public sealed record SiliconPpm(double Value) : ElementFieldBase(Value);
