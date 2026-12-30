namespace SYT.NPKTools.Optimization;

/// <summary>
/// Precision setting for silicon (Si) during optimization. A value of 0 leaves the element unconstrained; values up to 1 tighten the allowed deviation.
/// </summary>
public sealed record SiliconSettings(double Value = 1) : SettingsFieldBase(Value);
