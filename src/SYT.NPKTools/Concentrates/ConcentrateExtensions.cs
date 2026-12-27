using SYT.NPKTools.Fertilizers;
using SYT.NPKTools.Internal;

namespace SYT.NPKTools.Concentrates;

/// <summary>
/// Turns a working-strength recipe into concentrate tanks.
/// </summary>
public static class ConcentrateExtensions
{
    // What a saturated solution holds of calcium and of the anion alike, in mmol/L: CaSO4·2H2O at 18 °C
    // (Hulett and Allen, 1902) and CaHPO4·2H2O in CO2-free water at 25 °C, 0.136 g/L (Cameron and Seidell,
    // 1904). Both are quoted from A. Seidell, Solubilities of Inorganic and Organic Compounds, 2nd ed., 1919:
    // https://archive.org/details/solubilinorganic00seidrich
    private const double GypsumMillimolar = 14.8;
    private const double CalciumPhosphateMillimolar = 1.0;

    /// <summary>
    /// Splits a mix into two concentrate tanks, keeping calcium away from sulfate and phosphate.
    /// </summary>
    /// <param name="solution">
    /// The mix as the optimizer produced it, carrying the weights for its own water volume.
    /// </param>
    /// <param name="concentrateLiters">
    /// The volume of each of the two tanks. The whole recipe's salt goes into this much water, so a
    /// 100-liter recipe concentrated into 1 liter gives a 1:100 dilution.
    /// </param>
    /// <param name="solubility">
    /// The solubility figures to check each salt's tank strength against. Defaults to
    /// <see cref="SolubilityTable.Default"/>, which covers the preset catalogue; add your own salts with
    /// <see cref="SolubilityTable.With"/>, since a salt with no figure can only be reported as unchecked.
    /// </param>
    /// <returns>The tanks, the dilution ratio, and anything worth checking before mixing.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="solution"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="concentrateLiters"/> is not positive, or when two tanks of it hold more
    /// than the mix's own water volume — both go into the same reservoir, so together they have to fit.
    /// </exception>
    /// <remarks>
    /// <para>
    /// Each fertilizer's own <see cref="Fertilizer.Type"/> decides its tank. Where that is
    /// <see cref="ConcentrateType.None"/> — which is what a custom salt gets unless its author says
    /// otherwise — a tank is inferred from the composition and the inference is reported, because
    /// guessing silently is how a custom sulfate ends up next to calcium.
    /// </para>
    /// <para>
    /// The precipitation check is a screen, not a prediction. It asks two things of a tank. Does calcium
    /// from one salt share it with sulfate or phosphate from <em>another</em>? A salt carrying both
    /// internally — monocalcium phosphate, for instance — is not flagged by itself, but its calcium counts
    /// against everything else in the tank. And is there more of the pair than a saturated solution of
    /// gypsum, or of dibasic calcium phosphate, holds in pure water? That is a cautious line: strong
    /// nitrates keep several times more gypsum dissolved, and an acid tank more calcium phosphate. This
    /// library models neither pH nor ionic strength, so a flag means "probably", and what is not flagged
    /// is not guaranteed.
    /// </para>
    /// </remarks>
    public static ConcentratePlan AsConcentrate(
        this Solution solution,
        double concentrateLiters,
        SolubilityTable? solubility = null)
    {
        ArgumentNullException.ThrowIfNull(solution);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(concentrateLiters);

        solubility ??= SolubilityTable.Default;

        if (concentrateLiters * 2 > solution.WaterLiters)
        {
            throw new ArgumentOutOfRangeException(
                nameof(concentrateLiters),
                concentrateLiters,
                "Two concentrate tanks of this volume hold more than the working solution "
                    + $"({solution.WaterLiters} L).");
        }

        List<ConcentrateWarning> warnings = [];
        List<ConcentrateComponent> tankA = [];
        List<ConcentrateComponent> tankB = [];

        foreach (Fertilizer fertilizer in solution)
        {
            ConcentrateType tank = fertilizer.Type;

            if (tank == ConcentrateType.None)
            {
                tank = Infer(fertilizer);
                warnings.Add(new ConcentrateWarning(
                    ConcentrateWarningKind.TankInferred,
                    tank,
                    [fertilizer.Name.Value],
                    $"'{fertilizer.Name.Value}' has no tank assigned; tank {tank} was inferred from its "
                        + "composition. Set ConcentrateType explicitly to be sure."));
            }

            ConcentrateComponent component = new(
                fertilizer,
                fertilizer.Weight.Value / concentrateLiters,
                solubility.Limit(fertilizer.Name.Value));

            if (tank == ConcentrateType.B)
            {
                tankB.Add(component);
            }
            else
            {
                tankA.Add(component);
            }
        }

        warnings.AddRange(FindPrecipitationRisks(ConcentrateType.A, tankA));
        warnings.AddRange(FindPrecipitationRisks(ConcentrateType.B, tankB));

        ConcentrateTank tankOfA = new(ConcentrateType.A, tankA);
        ConcentrateTank tankOfB = new(ConcentrateType.B, tankB);

        List<string> unknownSolubility = [];
        double? maxRatio = null;

        foreach (ConcentrateTank tank in new[] { tankOfA, tankOfB })
        {
            unknownSolubility.AddRange(tank.Components
                .Where(c => c.SolubilityLimit is null)
                .Select(c => c.Fertilizer.Name.Value));

            warnings.AddRange(tank.Components
                .Where(c => c.ExceedsSolubility)
                .Select(c => new ConcentrateWarning(
                    ConcentrateWarningKind.SolubilityExceeded,
                    tank.Tank,
                    [c.Fertilizer.Name.Value],
                    $"Tank {tank.Tank} needs {c.GramsPerLiter:F1} g/L of '{c.Fertilizer.Name.Value}', "
                        + $"which dissolves to about {c.SolubilityLimit:F0} g/L at 20 °C, so it will "
                        + "probably not dissolve. Use a larger "
                        + "concentrate volume, or a more soluble source of that element.",
                    c.GramsPerLiter,
                    c.SolubilityLimit)));

            if (tank.IsSaturated)
            {
                warnings.Add(new ConcentrateWarning(
                    ConcentrateWarningKind.TankSaturated,
                    tank.Tank,
                    [.. tank.Components.Select(c => c.Fertilizer.Name.Value)],
                    $"Tank {tank.Tank} is at {tank.SaturationFraction:P0} of saturation: its salts "
                        + "together need more water than the tank holds, because they compete for the "
                        + "same water. Use a larger concentrate volume.",
                    tank.SaturationFraction,
                    1));
            }

            maxRatio = Smaller(maxRatio, CeilingFor(tank, solution.WaterLiters));
        }

        return new ConcentratePlan(
            tankOfA,
            tankOfB,
            concentrateLiters,
            solution.WaterLiters,
            warnings,
            unknownSolubility)
        {
            MaxDilutionRatio = maxRatio
        };
    }

    /// <summary>
    /// Works out how far a tank can be concentrated before it saturates.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Saturation rises in proportion to the dilution ratio — twice the ratio is twice the strength — so
    /// the ceiling is where the summed fractions reach 1. Returns null only when nothing in the tank has a
    /// finite known limit to bind against.
    /// </para>
    /// <para>
    /// Salts with no known limit are skipped rather than making the whole tank unbounded. Skipping them
    /// loosens the bound, which is a shame; treating the tank as unconstrained would <em>discard</em> the
    /// limits that are known, which is a defect — a tank holding one custom salt beside an over-limit MKP
    /// would report a ceiling taken from the other tank entirely, tens of times too high. This is the one
    /// place where the reasoning differs from <see cref="ConcentrateTank.SaturationFraction"/>, which is
    /// null on an unknown because a partial sum there would read as a verdict on the tank. Here a partial
    /// bound is still a bound, and the salts left out of it are named in
    /// <see cref="ConcentratePlan.UnknownSolubility"/>.
    /// </para>
    /// </remarks>
    private static double? CeilingFor(ConcentrateTank tank, double workingLiters)
    {
        double saturationPerUnitRatio = tank.Components
            .Where(c => c.SolubilityLimit is not null && double.IsFinite(c.SolubilityLimit.Value))
            .Sum(c => c.Grams / (workingLiters * c.SolubilityLimit!.Value));

        return saturationPerUnitRatio > 0 ? 1 / saturationPerUnitRatio : null;
    }

    private static double? Smaller(double? left, double? right) =>
        left is null ? right : right is null ? left : Math.Min(left.Value, right.Value);

    /// <summary>
    /// Picks a tank for a fertilizer that does not declare one, from what it contains.
    /// </summary>
    /// <remarks>
    /// Calcium goes to A and sulfate or phosphate to B, which is the convention the tanks exist to serve.
    /// A salt carrying calcium <em>and</em> phosphate internally goes to B: it is soluble in itself, and B
    /// is where the phosphate it would otherwise meet already is. Anything carrying none of the three —
    /// a nitrate, urea — is chemically welcome in either, and lands in A because that is where the
    /// convention puts the bulk of the nitrogen.
    /// </remarks>
    private static ConcentrateType Infer(Fertilizer fertilizer)
    {
        bool hasSulfateOrPhosphate = fertilizer.Sulfur.Value > 0 || fertilizer.Phosphorus.Value > 0;

        if (hasSulfateOrPhosphate)
        {
            return ConcentrateType.B;
        }

        return ConcentrateType.A;
    }

    /// <summary>
    /// Flags calcium meeting another salt's sulfate or phosphate in one tank, above what stays dissolved.
    /// </summary>
    private static IEnumerable<ConcentrateWarning> FindPrecipitationRisks(
        ConcentrateType tank,
        IReadOnlyList<ConcentrateComponent> components)
    {
        List<string> collidingAnions =
        [
            .. Colliding(components, f => f.Sulfur.Value, AtomicMasses.S, GypsumMillimolar),
            .. Colliding(components, f => f.Phosphorus.Value, AtomicMasses.P, CalciumPhosphateMillimolar)
        ];

        if (collidingAnions.Count == 0)
        {
            yield break;
        }

        string[] calciumSources =
            [.. components.Where(c => c.Fertilizer.Calcium.Value > 0).Select(c => c.Fertilizer.Name.Value)];
        string[] anionSources = [.. collidingAnions.Distinct()];

        yield return new ConcentrateWarning(
            ConcentrateWarningKind.PrecipitationRisk,
            tank,
            [.. calciumSources.Union(anionSources)],
            $"Tank {tank} holds calcium ({string.Join(", ", calciumSources)}) together with sulfate or "
                + $"phosphate ({string.Join(", ", anionSources)}). At this strength they will probably settle "
                + "out as gypsum or calcium phosphate, even though they stay dissolved at working strength. "
                + "Move one group to the other tank; replace a salt that carries both.");
    }

    /// <summary>
    /// Names the salts supplying an anion, when another salt's calcium meets it above saturation.
    /// </summary>
    private static IEnumerable<string> Colliding(
        IReadOnlyList<ConcentrateComponent> components,
        Func<Fertilizer, double> anionPercent,
        double anionMass,
        double saturatedMillimolar)
    {
        ConcentrateComponent[] calcium = [.. components.Where(c => c.Fertilizer.Calcium.Value > 0)];
        ConcentrateComponent[] anions = [.. components.Where(c => anionPercent(c.Fertilizer) > 0)];

        // One and the same salt on both sides is a compound, not a collision.
        if (!calcium.Any(c => anions.Any(a => !ReferenceEquals(a, c))))
        {
            return [];
        }

        double product = calcium.Sum(c => Millimolar(c, c.Fertilizer.Calcium.Value, AtomicMasses.Ca))
            * anions.Sum(a => Millimolar(a, anionPercent(a.Fertilizer), anionMass));

        return product > saturatedMillimolar * saturatedMillimolar
            ? anions.Select(a => a.Fertilizer.Name.Value)
            : [];
    }

    // 1 g/L of a salt holding 1% of an element is 10 mg/L of that element.
    private static double Millimolar(ConcentrateComponent component, double percent, double atomicMass) =>
        component.GramsPerLiter * percent * 10 / atomicMass;
}
