namespace TheCounterspy.Core;

/// <summary>Why a mission ended.</summary>
public enum EndCause
{
    /// <summary>The agent got out with every paper.</summary>
    Completed,

    /// <summary>A guard caught the agent.</summary>
    Captured,

    /// <summary>The spy caught the agent.</summary>
    CaughtBySpy,
}

/// <summary>How a mission went.</summary>
/// <param name="Cause">Why it ended.</param>
/// <param name="Seconds">How long it took.</param>
/// <param name="ParSeconds">Time to beat for the fast star.</param>
/// <param name="Alarms">Alarms raised before the last paper.</param>
/// <param name="PapersTaken">Papers stolen.</param>
/// <param name="TotalPapers">Papers in the building.</param>
/// <param name="SpyName">The name in the papers.</param>
public sealed record MissionResult(
    EndCause Cause,
    float Seconds,
    float ParSeconds,
    int Alarms,
    int PapersTaken,
    int TotalPapers,
    string SpyName)
{
    /// <summary>Stars a mission can give.</summary>
    public const int MaxStars = 3;

    /// <summary>True if the contract was fulfilled.</summary>
    public bool IsCompleted => Cause == EndCause.Completed;

    /// <summary>Star for fulfilling the contract.</summary>
    public bool CompletedStar => IsCompleted;

    /// <summary>Star for taking every paper without raising the alarm.</summary>
    public bool GhostStar => IsCompleted && Alarms == 0;

    /// <summary>Star for beating the par time.</summary>
    public bool FastStar => IsCompleted && Seconds <= ParSeconds;

    /// <summary>Total stars, from 0 to 3.</summary>
    public int Stars => (CompletedStar ? 1 : 0) + (GhostStar ? 1 : 0) + (FastStar ? 1 : 0);
}
