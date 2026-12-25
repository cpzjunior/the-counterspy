using TheCounterspy.Core.People;

namespace TheCounterspy.Core;

/// <summary>
/// The numbers of a mission. Contracts and the quick mission screen start from these defaults
/// and change them with <c>with</c>, so a new variant is data, not code.
/// </summary>
public sealed record MissionRules
{
    /// <summary>Employees under suspicion (4 to 8).</summary>
    public int Suspects { get; init; } = 5;

    /// <summary>Honest clues (1 to 4).</summary>
    public int TrueClues { get; init; } = 3;

    /// <summary>Planted clues (0 or 1).</summary>
    public int PlantedClues { get; init; }

    /// <summary>Guards on duty.</summary>
    public int Guards { get; init; } = 2;

    /// <summary>What kind of guards.</summary>
    public GuardKind GuardKind { get; init; } = GuardKind.Officer;

    /// <summary>Multiplies how fast suspicion rises: below 1 is forgiving.</summary>
    public float SuspicionFactor { get; init; } = 1f;

    /// <summary>Chance that an employee's next stroll goes to another floor.</summary>
    public float StaffRoamChance { get; init; } = 0.1f;

    /// <summary>True if the building is dark: the player sees little beyond the lights.</summary>
    public bool IsDark { get; init; }

    /// <summary>True if the exposed spy runs for the street instead of giving up.</summary>
    public bool SpyFlees { get; init; }

    /// <summary>Wrong accusations that end the mission.</summary>
    public int MaxWrongAccusations { get; init; } = 2;

    /// <summary>Time to beat for the fast star.</summary>
    public float ParSeconds { get; init; } = 120f;
}
