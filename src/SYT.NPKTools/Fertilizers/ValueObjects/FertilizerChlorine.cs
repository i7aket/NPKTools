namespace SYT.NPKTools.Fertilizers;
/// <summary>
/// Represents the chlorine content in the fertilizer, expressed as a single value.
/// </summary>
public sealed record FertilizerChlorine(double Value) : ElementFieldBase(Value);
