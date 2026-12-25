using TheCounterspy.Core.People;

namespace TheCounterspy.Core;

/// <summary>
/// The numbers of a mission. Contracts and the quick mission screen start from these defaults
/// and change them with <c>with</c>, so a new variant is data, not code.
/// </summary>
public sealed record MissionRules
{
    /// <summary>Papers to steal.</summary>
    public int Papers { get; init; } = 3;

    /// <summary>Employees in the building, all of them possible witnesses.</summary>
    public int Staff { get; init; } = 5;

    /// <summary>Guards on duty.</summary>
    public int Guards { get; init; } = 2;

    /// <summary>What kind of guards.</summary>
    public GuardKind GuardKind { get; init; } = GuardKind.Officer;

    /// <summary>Multiplies how fast suspicion rises: below 1 is forgiving.</summary>
    public float SuspicionFactor { get; init; } = 1f;

    /// <summary>Chance that an employee's next stroll goes to another floor.</summary>
    public float StaffRoamChance { get; init; } = 0.1f;

    /// <summary>Seconds between the last paper and the moment the guards start to run.</summary>
    public float HeadStartSeconds { get; init; } = 3f;

    /// <summary>True if the building is dark: the player sees little beyond the lights.</summary>
    public bool IsDark { get; init; }

    /// <summary>True if the spy joins the lockdown and hunts the agent.</summary>
    public bool SpyHunts { get; init; }

    /// <summary>Time to beat for the fast star.</summary>
    public float ParSeconds { get; init; } = 120f;
}
