using System.Collections.Generic;
using TheCounterspy.Core.Building;

namespace TheCounterspy.Core.People;

/// <summary>What the agent is dressed as.</summary>
public enum Outfit
{
    /// <summary>No disguise: a visitor in a coat.</summary>
    Visitor,

    /// <summary>Cleaner's overalls.</summary>
    Cleaner,

    /// <summary>Office clothes.</summary>
    Office,

    /// <summary>A lab coat.</summary>
    Technician,

    /// <summary>A security uniform.</summary>
    Guard,
}

/// <summary>What a disguise allows.</summary>
/// <param name="Clearance">Zones where nobody asks questions.</param>
/// <param name="TamperFactor">How suspicious searching looks: 1 is normal, lower looks more like work.</param>
/// <param name="KnownToGuards">True if real guards notice a stranger in this outfit up close.</param>
public sealed record OutfitProfile(IReadOnlySet<Zone> Clearance, float TamperFactor, bool KnownToGuards);

/// <summary>The disguises as data: each one opens some doors and has its own weakness.</summary>
public static class OutfitCatalog
{
    private static readonly Dictionary<Outfit, OutfitProfile> Profiles = new()
    {
        [Outfit.Visitor] = new(new HashSet<Zone> { Zone.Public }, 1f, false),
        [Outfit.Cleaner] = new(new HashSet<Zone> { Zone.Public, Zone.Office }, 0.8f, false),
        [Outfit.Office] = new(new HashSet<Zone> { Zone.Public, Zone.Office }, 0.5f, false),
        [Outfit.Technician] = new(new HashSet<Zone> { Zone.Public, Zone.Office, Zone.Tech }, 0.5f, false),
        [Outfit.Guard] = new(new HashSet<Zone> { Zone.Public, Zone.Office, Zone.Tech, Zone.Security }, 0.5f, true),
    };

    /// <summary>Profile of an outfit.</summary>
    /// <param name="outfit">Which outfit.</param>
    public static OutfitProfile Get(Outfit outfit) => Profiles[outfit];

    /// <summary>True if the outfit belongs in a zone.</summary>
    /// <param name="outfit">Which outfit.</param>
    /// <param name="zone">Which zone.</param>
    public static bool Allows(Outfit outfit, Zone zone) => Profiles[outfit].Clearance.Contains(zone);
}
