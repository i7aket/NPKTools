namespace SYT.NPKTools.Fertilizers;
/// <summary>
/// Represents the sodium content in the fertilizer, expressed as a single value.
/// </summary>
public sealed record FertilizerSodium(double Value) : ElementFieldBase(Value);
