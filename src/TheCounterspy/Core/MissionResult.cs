namespace TheCounterspy.Core;

/// <summary>Why a mission ended.</summary>
public enum EndCause
{
    /// <summary>The spy was exposed and the agent got out.</summary>
    Completed,

    /// <summary>A guard caught the agent.</summary>
    Captured,

    /// <summary>Too many innocent people were accused.</summary>
    CoverBlown,

    /// <summary>The exposed spy reached the street first.</summary>
    SpyEscaped,
}

/// <summary>How a mission went.</summary>
/// <param name="Cause">Why it ended.</param>
/// <param name="Seconds">How long it took.</param>
/// <param name="ParSeconds">Time to beat for the fast star.</param>
/// <param name="Alarms">Times the guards gave chase.</param>
/// <param name="WrongAccusations">Innocent people accused.</param>
/// <param name="CluesFound">Clues found.</param>
/// <param name="TotalClues">Clues in the building.</param>
public sealed record MissionResult(
    EndCause Cause,
    float Seconds,
    float ParSeconds,
    int Alarms,
    int WrongAccusations,
    int CluesFound,
    int TotalClues)
{
    /// <summary>Stars a mission can give.</summary>
    public const int MaxStars = 3;

    /// <summary>True if the contract was fulfilled.</summary>
    public bool IsCompleted => Cause == EndCause.Completed;

    /// <summary>Star for fulfilling the contract.</summary>
    public bool CompletedStar => IsCompleted;

    /// <summary>Star for never raising the alarm nor accusing an innocent.</summary>
    public bool GhostStar => IsCompleted && Alarms == 0 && WrongAccusations == 0;

    /// <summary>Star for beating the par time.</summary>
    public bool FastStar => IsCompleted && Seconds <= ParSeconds;

    /// <summary>Total stars, from 0 to 3.</summary>
    public int Stars => (CompletedStar ? 1 : 0) + (GhostStar ? 1 : 0) + (FastStar ? 1 : 0);
}
