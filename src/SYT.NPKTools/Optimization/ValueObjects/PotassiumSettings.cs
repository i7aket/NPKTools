namespace SYT.NPKTools.Optimization;

/// <summary>
/// Precision setting for potassium (K) during optimization. A value of 0 leaves the element unconstrained; values up to 1 tighten the allowed deviation.
/// </summary>
public sealed record PotassiumSettings(double Value = 1) : SettingsFieldBase(Value);
