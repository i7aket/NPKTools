namespace SYT.NPKTools.Fertilizers;
/// <summary>
/// Represents the sulfur content in the fertilizer, expressed as a single value.
/// </summary>
public sealed record FertilizerSulfur(double Value) : ElementFieldBase(Value);
