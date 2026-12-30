namespace SYT.NPKTools.Fertilizers;
/// <summary>
/// Represents the nitrogen content in the fertilizer, differentiated by nitrate, ammonium, and amide forms.
/// </summary>
public sealed record FertilizerNitrogen
{
    public double Nitrate { get; }
    public double Ammonium { get; }
    public double Amide { get; }
    public double Value => Nitrate + Ammonium + Amide;


    public FertilizerNitrogen(double nitrate = 0, double ammonium = 0, double amide = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(nitrate);
        ArgumentOutOfRangeException.ThrowIfNegative(ammonium);
        ArgumentOutOfRangeException.ThrowIfNegative(amide);
        Nitrate = nitrate;
        Ammonium = ammonium;
        Amide = amide;
    }
}
