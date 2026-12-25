using TheCounterspy.Core.Building;
using TheCounterspy.Core.People;

namespace TheCounterspy.Core.Events;

/// <summary>A paper was stolen.</summary>
/// <param name="Place">Where.</param>
/// <param name="Taken">Papers taken so far.</param>
/// <param name="Total">Papers in the building.</param>
public sealed record PaperTaken(Place Place, int Taken, int Total);

/// <summary>The last paper is gone and the building is being locked down.</summary>
/// <param name="HeadStartSeconds">Time until the guards move.</param>
public sealed record LockdownStarted(float HeadStartSeconds);

/// <summary>An employee saw the agent snooping and called a guard.</summary>
/// <param name="Index">Which employee.</param>
public sealed record WitnessCalled(int Index);

/// <summary>Something made a noise that guards may follow.</summary>
/// <param name="Place">Where.</param>
/// <param name="IsSafe">True for the click of a safe, false if the agent did it on purpose.</param>
public sealed record NoiseMade(Place Place, bool IsSafe);

/// <summary>The spy stopped pretending and hunts the agent.</summary>
/// <param name="Index">Which employee.</param>
public sealed record SpyRevealed(int Index);

/// <summary>The light of a room was turned on or off.</summary>
/// <param name="Place">Where the switch is.</param>
/// <param name="IsOn">True if the light is on now.</param>
public sealed record LightChanged(Place Place, bool IsOn);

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

/// <summary>Somebody started to find the agent odd. Raised once per incident, not every frame.</summary>
/// <param name="Reason">What looks odd.</param>
public sealed record SuspicionStarted(SuspicionReason Reason);

/// <summary>The agent's cover is blown and guards give chase.</summary>
/// <param name="Place">Where the agent was seen.</param>
public sealed record AlarmRaised(Place Place);

/// <summary>The guards gave up the chase.</summary>
public sealed record AlarmEnded;

/// <summary>An elevator arrived at a floor.</summary>
/// <param name="Place">Where.</param>
public sealed record ElevatorArrived(Place Place);

/// <summary>The mission is over.</summary>
/// <param name="Result">How it went.</param>
public sealed record MissionEnded(MissionResult Result);
