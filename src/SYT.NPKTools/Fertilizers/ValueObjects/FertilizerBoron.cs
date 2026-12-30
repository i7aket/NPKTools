namespace SYT.NPKTools.Fertilizers;
/// <summary>
/// Represents the boron content in the fertilizer, expressed as a single value.
/// </summary>
public sealed record FertilizerBoron(double Value) : ElementFieldBase(Value);
