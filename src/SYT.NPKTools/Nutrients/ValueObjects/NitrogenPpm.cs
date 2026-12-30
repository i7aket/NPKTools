namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Represents the nitrogen content in a solution, expressed in parts per million (ppm).
/// This value object captures three common forms of nitrogen: nitrate, ammonium, and amide.
/// </summary>
public sealed record NitrogenPpm
{
    /// <summary>
    /// Gets the concentration of nitrate (NO3-) nitrogen in parts per million.
    /// </summary>
    public double Nitrate { get; }
    /// <summary>
    /// Gets the concentration of ammonium (NH4+) nitrogen in parts per million.
    /// </summary>
    public double Ammonium { get; }
    /// <summary>
    /// Gets the concentration of amide nitrogen in parts per million.
    /// </summary>
    public double Amide { get; }
    /// <summary>
    /// Calculates the total nitrogen content by summing the concentrations of nitrate, ammonium, and amide forms.
    /// </summary>
    public double Value => Nitrate + Ammonium + Amide;

    /// <summary>
    /// Initializes a new instance of the <see cref="NitrogenPpm"/> class with specified values for nitrate, ammonium, and amide.
    /// </summary>
    /// <param name="nitrate">The concentration of nitrate nitrogen in ppm.</param>
    /// <param name="ammonium">The concentration of ammonium nitrogen in ppm.</param>
    /// <param name="amide">The concentration of amide nitrogen in ppm.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown if any nitrogen value is negative.</exception>

    public NitrogenPpm(double nitrate = 0, double ammonium = 0, double amide = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(nitrate);
        ArgumentOutOfRangeException.ThrowIfNegative(ammonium);
        ArgumentOutOfRangeException.ThrowIfNegative(amide);
        Nitrate = nitrate;
        Ammonium = ammonium;
        Amide = amide;
    }
}
