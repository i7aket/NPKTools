using SYT.NPKTools.Fertilizers;
using SYT.NPKTools.Nutrients;

namespace SYT.NPKTools.Optimization;

/// <summary>
/// Defines a contract for optimizing fertilizer usage based on target PPM (parts per million) values.
/// </summary>
public interface IFertilizerOptimizer
{
    /// <summary>
    /// Optimizes the amount of each fertilizer in a collection to meet specified nutrient targets based on the given settings.
    /// The mix is the cheapest when every fertilizer has a price, and the lightest otherwise.
    /// </summary>
    /// <param name="target">The target PPM values for each nutrient, including volume of water.</param>
    /// <param name="sourceCollection">The collection of fertilizers available for optimization.</param>
    /// <param name="settings">Settings to guide the optimization process.</param>
    /// <returns>
    /// A solution detailing the optimized quantities of each fertilizer to meet the nutrient targets.
    /// It is empty when the target needs nothing added, and null when no mix reaches the target.
    /// </returns>
    Solution? Optimize(PpmTarget target, IReadOnlyList<Fertilizer> sourceCollection, SolutionFinderSettings settings);
}
