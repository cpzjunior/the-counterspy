using TheCounterspy.Core.Building;
using TheCounterspy.Core.People;

namespace TheCounterspy.Core;

/// <summary>Something the agent does that takes a moment. Walking away cancels it.</summary>
public enum AgentAction
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>Searching a desk.</summary>
    Searching,

    /// <summary>Putting on a disguise.</summary>
    Changing,

    /// <summary>Confronting a suspect.</summary>
    Accusing,
}

/// <summary>The player's character. The mission changes it; everybody else only reads.</summary>
public sealed class Agent
{
    /// <summary>Walking speed, in pixels per second.</summary>
    public const float WalkSpeed = 105f;

    /// <summary>Running speed; faster than any guard.</summary>
    public const float RunSpeed = 185f;

    /// <summary>Brings the agent in through the street door.</summary>
    /// <param name="start">Where the mission starts.</param>
    public Agent(Place start)
    {
        Body = new Walker(start);
    }

    /// <summary>Place and movement.</summary>
    public Walker Body { get; }

    /// <summary>Current disguise.</summary>
    public Outfit Outfit { get; internal set; } = Outfit.Visitor;

    /// <summary>Seconds during which the guards still look for this outfit.</summary>
    public float WantedLeft { get; internal set; }

    /// <summary>True while running.</summary>
    public bool IsRunning { get; internal set; }

    /// <summary>The locker the agent is in, if any.</summary>
    public Spot? HidingIn { get; internal set; }

    /// <summary>The elevator the agent is in, if any.</summary>
    public Elevator? Riding { get; internal set; }

    /// <summary>What the agent is busy with.</summary>
    public AgentAction Action { get; internal set; }

    /// <summary>Progress of <see cref="Action"/>, from 0 to 1.</summary>
    public float ActionProgress { get; internal set; }

    /// <summary>Seconds the agent is still dazed (smoke bomb) and cannot move.</summary>
    public float DazedLeft { get; internal set; }

    /// <summary>True if anybody could see the agent: not in a locker, on the stairs or in a moving elevator.</summary>
    public bool IsVisible => HidingIn is null && !Body.IsOnStairs && Riding is not { IsMoving: true };
}
