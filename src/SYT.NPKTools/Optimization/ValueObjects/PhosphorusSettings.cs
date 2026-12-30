namespace SYT.NPKTools.Optimization;

/// <summary>
/// Precision setting for phosphorus (P) during optimization. A value of 0 leaves the element unconstrained; values up to 1 tighten the allowed deviation.
/// </summary>
public sealed record PhosphorusSettings(double Value = 1) : SettingsFieldBase(Value);
