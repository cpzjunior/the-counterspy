using System;
using TheCounterspy.Core.Building;
using TheCounterspy.Core.People;

namespace TheCounterspy.Core;

/// <summary>What makes the agent look odd to somebody watching.</summary>
public enum SuspicionReason
{
    /// <summary>Nothing: the agent blends in.</summary>
    None,

    /// <summary>In a zone where this outfit does not belong.</summary>
    Trespassing,

    /// <summary>The outfit was seen during an alarm and everybody is looking for it.</summary>
    Wanted,

    /// <summary>Searching a desk or changing clothes.</summary>
    Tampering,

    /// <summary>Running indoors.</summary>
    Running,

    /// <summary>A real guard looks closely at somebody in a guard uniform.</summary>
    Impostor,

    /// <summary>A guard is close enough to doubt any disguise.</summary>
    CloseLook,
}

/// <summary>What the agent is doing, as an onlooker would describe it.</summary>
/// <param name="Outfit">What they wear.</param>
/// <param name="Zone">Where they are.</param>
/// <param name="IsWanted">True if the outfit is being looked for.</param>
/// <param name="IsRunning">True if running.</param>
/// <param name="IsTampering">True if searching or changing clothes.</param>
public readonly record struct Conduct(Outfit Outfit, Zone Zone, bool IsWanted, bool IsRunning, bool IsTampering);

/// <summary>
/// Turns conduct into suspicion. A pure function: the same conduct always looks the same, which
/// makes the stealth rules easy to test and to explain to the player.
/// </summary>
public static class SuspicionRules
{
    /// <summary>Suspicion at which the alarm goes off.</summary>
    public const float AlarmLevel = 100f;

    /// <summary>Suspicion at which a guard walks over to have a look.</summary>
    public const float InvestigateLevel = 45f;

    /// <summary>Suspicion lost per second while nobody finds the agent odd.</summary>
    public const float DecayPerSecond = 14f;

    /// <summary>Seconds after the last odd look before suspicion starts to fall.</summary>
    public const float DecayDelay = 1f;

    /// <summary>Distance at which a guard sees through a guard uniform.</summary>
    public const float ImpostorDistance = 60f;

    /// <summary>Distance at which a guard starts to doubt any outfit: a disguise only buys time.</summary>
    public const float CloseLookDistance = 90f;

    /// <summary>The oddest thing about the agent, and how fast it raises suspicion.</summary>
    /// <param name="conduct">What the agent is doing.</param>
    /// <param name="distanceToGuard">Distance to the guard watching, or null for a camera.</param>
    /// <returns>The reason and the suspicion gained per second, before the distance is considered.</returns>
    public static (SuspicionReason Reason, float PerSecond) Judge(Conduct conduct, float? distanceToGuard)
    {
        var profile = OutfitCatalog.Get(conduct.Outfit);

        // Only the oddest thing counts. Adding everything up would punish the player for reasons
        // that no single message on screen could explain.
        var (reason, rate) = (SuspicionReason.None, 0f);
        void Consider(bool applies, SuspicionReason candidate, float perSecond)
        {
            if (applies && perSecond > rate)
            {
                (reason, rate) = (candidate, perSecond);
            }
        }

        Consider(!profile.Clearance.Contains(conduct.Zone), SuspicionReason.Trespassing, 44f);
        Consider(conduct.IsWanted, SuspicionReason.Wanted, 40f);
        Consider(conduct.IsTampering, SuspicionReason.Tampering, 50f * profile.TamperFactor);
        Consider(conduct.IsRunning, SuspicionReason.Running, 28f);
        Consider(profile.KnownToGuards && distanceToGuard <= ImpostorDistance, SuspicionReason.Impostor, 34f);
        Consider(distanceToGuard <= CloseLookDistance, SuspicionReason.CloseLook, 22f);
        return (reason, rate);
    }

    /// <summary>Close observers are surer of what they see: 1.4 next to the agent, 0.6 at full range.</summary>
    /// <param name="distance">Distance to the agent.</param>
    /// <param name="range">Longest distance the observer can see.</param>
    public static float DistanceFactor(float distance, float range) => 1.4f - 0.8f * Math.Clamp(distance / range, 0f, 1f);
}
