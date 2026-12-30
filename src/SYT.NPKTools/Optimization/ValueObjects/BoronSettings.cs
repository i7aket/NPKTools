namespace SYT.NPKTools.Optimization;

/// <summary>
/// Precision setting for boron (B) during optimization. A value of 0 leaves the element unconstrained; values up to 1 tighten the allowed deviation.
/// </summary>
public sealed record BoronSettings(double Value = 1) : SettingsFieldBase(Value);
