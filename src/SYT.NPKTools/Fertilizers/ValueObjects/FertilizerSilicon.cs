namespace SYT.NPKTools.Fertilizers;
/// <summary>
/// Represents the silicon content in the fertilizer, expressed as a single value.
/// </summary>
public sealed record FertilizerSilicon(double Value) : ElementFieldBase(Value);
