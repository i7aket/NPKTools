namespace SYT.NPKTools.Fertilizers;
/// <summary>
/// Represents the phosphorus content in the fertilizer, expressed as a single value.
/// </summary>
public sealed record FertilizerPhosphorus(double Value) : ElementFieldBase(Value);
