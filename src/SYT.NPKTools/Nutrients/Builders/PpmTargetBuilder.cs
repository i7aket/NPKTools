namespace SYT.NPKTools.Nutrients;

/// <summary>
/// Fluent builder for <see cref="PpmTarget"/>. Each element may be set at most once.
/// Elements left unset read as zero and are listed in <see cref="PpmTarget.Unset"/>, and the water volume
/// defaults to one liter.
/// </summary>
public sealed class PpmTargetBuilder : PpmTargetBuilderBase<PpmTargetBuilder>;
