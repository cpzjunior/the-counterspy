using TheCounterspy.Core.People;

namespace TheCounterspy.Core.Investigation;

/// <summary>A piece of evidence: "the spy has this trait". Planted evidence lies.</summary>
/// <param name="Trait">What the evidence says about the spy.</param>
/// <param name="IsPlanted">True if the spy left it to mislead. The player is never told which one it is.</param>
public sealed record Clue(Trait Trait, bool IsPlanted);
