namespace SYT.NPKTools.Fertilizers;
/// <summary>
/// Represents the selenium content in the fertilizer, expressed as a single value.
/// </summary>
public sealed record FertilizerSelenium(double Value) : ElementFieldBase(Value);
