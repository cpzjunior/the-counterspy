namespace TheCounterspy.Core.People;

/// <summary>The kinds of guard, from sleepy to sharp.</summary>
public enum GuardKind
{
    /// <summary>First week on the job.</summary>
    Rookie,

    /// <summary>The usual guard.</summary>
    Officer,

    /// <summary>Has seen everything, and sees far.</summary>
    Veteran,
}

/// <summary>How a guard moves and sees. A new kind of guard is a new line of data.</summary>
/// <param name="WalkSpeed">Patrol speed, in pixels per second.</param>
/// <param name="RunSpeed">Chase speed. Always below the agent's run, so fleeing is possible.</param>
/// <param name="SightRange">How far they see, in pixels.</param>
/// <param name="PauseSeconds">Rest between two legs of the patrol.</param>
/// <param name="RoamChance">Chance of patrolling another floor next.</param>
/// <param name="ReactionSeconds">Surprise before a chase starts: the agent's head start.</param>
public sealed record GuardProfile(float WalkSpeed, float RunSpeed, float SightRange, float PauseSeconds, float RoamChance, float ReactionSeconds);

/// <summary>The guards as data.</summary>
public static class GuardCatalog
{
    /// <summary>Profile of a kind of guard.</summary>
    /// <param name="kind">Which kind.</param>
    public static GuardProfile Get(GuardKind kind) => kind switch
    {
        GuardKind.Rookie => new GuardProfile(50f, 130f, 200f, 3.5f, 0f, 1.6f),
        GuardKind.Officer => new GuardProfile(58f, 155f, 240f, 2.6f, 0.15f, 1.1f),
        _ => new GuardProfile(66f, 170f, 270f, 2f, 0.3f, 0.8f),
    };
}
