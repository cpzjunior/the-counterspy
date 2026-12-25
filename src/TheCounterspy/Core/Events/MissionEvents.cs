using TheCounterspy.Core.Building;
using TheCounterspy.Core.People;

namespace TheCounterspy.Core.Events;

/// <summary>A clue was found.</summary>
/// <param name="Trait">What it says about the spy.</param>
/// <param name="Place">Where.</param>
/// <param name="Found">Clues found so far.</param>
/// <param name="Total">Clues in the building.</param>
public sealed record ClueFound(Trait Trait, Place Place, int Found, int Total);

/// <summary>A desk was searched for nothing.</summary>
/// <param name="Place">Where.</param>
public sealed record SearchedNothing(Place Place);

/// <summary>The agent put on a disguise.</summary>
/// <param name="Outfit">The new outfit.</param>
/// <param name="Place">Where.</param>
public sealed record OutfitChanged(Outfit Outfit, Place Place);

/// <summary>The agent climbed into or out of a locker.</summary>
/// <param name="IsHidden">True when climbing in.</param>
/// <param name="Place">Where.</param>
public sealed record HidingChanged(bool IsHidden, Place Place);

/// <summary>A suspect was seen up close and written into the dossier.</summary>
/// <param name="Index">Which suspect.</param>
public sealed record SuspectObserved(int Index);

/// <summary>Somebody started to find the agent odd. Raised once per incident, not every frame.</summary>
/// <param name="Reason">What looks odd.</param>
public sealed record SuspicionStarted(SuspicionReason Reason);

/// <summary>The agent's cover is blown and guards give chase.</summary>
/// <param name="Place">Where the agent was seen.</param>
public sealed record AlarmRaised(Place Place);

/// <summary>The guards gave up the chase.</summary>
public sealed record AlarmEnded;

/// <summary>An innocent was accused.</summary>
/// <param name="Index">Which suspect.</param>
/// <param name="MistakesLeft">Accusations that may still go wrong before the mission fails.</param>
public sealed record AccusedInnocent(int Index, int MistakesLeft);

/// <summary>The spy was accused and is making a run for it.</summary>
/// <param name="Index">Which suspect.</param>
public sealed record SpyFled(int Index);

/// <summary>The spy was caught; now the agent has to get out.</summary>
/// <param name="Index">Which suspect.</param>
public sealed record SpyExposed(int Index);

/// <summary>An elevator arrived at a floor.</summary>
/// <param name="Place">Where.</param>
public sealed record ElevatorArrived(Place Place);

/// <summary>The mission is over.</summary>
/// <param name="Result">How it went.</param>
public sealed record MissionEnded(MissionResult Result);
