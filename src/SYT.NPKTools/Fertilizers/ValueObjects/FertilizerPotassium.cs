namespace SYT.NPKTools.Fertilizers;
/// <summary>
/// Represents the potassium content in the fertilizer, expressed as a single value.
/// </summary>
public sealed record FertilizerPotassium(double Value) : ElementFieldBase(Value);
