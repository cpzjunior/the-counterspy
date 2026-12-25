using System;
using System.Collections.Generic;
using System.Linq;

namespace TheCounterspy.Core.People;

/// <summary>The kinds of detail that tell people apart.</summary>
public enum TraitKind
{
    /// <summary>Hair color.</summary>
    Hair,

    /// <summary>Something they wear.</summary>
    Accessory,

    /// <summary>Color of the badge.</summary>
    Badge,

    /// <summary>What they do when they stop.</summary>
    Habit,
}

/// <summary>Every value of every kind of trait. The first word is the kind (see <see cref="TraitCatalog"/>).</summary>
public enum Trait
{
    /// <summary>Black hair.</summary>
    HairBlack,

    /// <summary>Blond hair.</summary>
    HairBlond,

    /// <summary>Red hair.</summary>
    HairRed,

    /// <summary>Gray hair.</summary>
    HairGray,

    /// <summary>Wears glasses.</summary>
    AccessoryGlasses,

    /// <summary>Wears a hat.</summary>
    AccessoryHat,

    /// <summary>Wears a scarf.</summary>
    AccessoryScarf,

    /// <summary>Wears headphones.</summary>
    AccessoryHeadphones,

    /// <summary>Blue badge.</summary>
    BadgeBlue,

    /// <summary>Green badge.</summary>
    BadgeGreen,

    /// <summary>Yellow badge.</summary>
    BadgeYellow,

    /// <summary>Purple badge.</summary>
    BadgePurple,

    /// <summary>Always drinking coffee.</summary>
    HabitCoffee,

    /// <summary>Always on the phone.</summary>
    HabitPhone,

    /// <summary>Always reading.</summary>
    HabitReading,

    /// <summary>Always whistling.</summary>
    HabitWhistling,
}

/// <summary>Groups the traits by kind.</summary>
public static class TraitCatalog
{
    /// <summary>Values each kind has.</summary>
    public const int ValuesPerKind = 4;

    /// <summary>Every kind, in dossier order.</summary>
    public static IReadOnlyList<TraitKind> Kinds { get; } = Enum.GetValues<TraitKind>();

    /// <summary>Kind of a trait. The enum lists the values kind by kind, four each.</summary>
    /// <param name="trait">The trait.</param>
    public static TraitKind KindOf(Trait trait) => (TraitKind)((int)trait / ValuesPerKind);

    /// <summary>The values of a kind.</summary>
    /// <param name="kind">Which kind.</param>
    public static IReadOnlyList<Trait> ValuesOf(TraitKind kind) =>
        Enumerable.Range((int)kind * ValuesPerKind, ValuesPerKind).Select(value => (Trait)value).ToArray();
}

/// <summary>One person's traits, one per kind.</summary>
/// <param name="Hair">Hair color.</param>
/// <param name="Accessory">Accessory.</param>
/// <param name="Badge">Badge color.</param>
/// <param name="Habit">Habit.</param>
public sealed record TraitSet(Trait Hair, Trait Accessory, Trait Badge, Trait Habit)
{
    /// <summary>The trait of a kind.</summary>
    /// <param name="kind">Which kind.</param>
    public Trait this[TraitKind kind] => kind switch
    {
        TraitKind.Hair => Hair,
        TraitKind.Accessory => Accessory,
        TraitKind.Badge => Badge,
        _ => Habit,
    };

    /// <summary>A copy with one trait changed.</summary>
    /// <param name="trait">The new trait; it replaces the one of the same kind.</param>
    public TraitSet With(Trait trait) => TraitCatalog.KindOf(trait) switch
    {
        TraitKind.Hair => this with { Hair = trait },
        TraitKind.Accessory => this with { Accessory = trait },
        TraitKind.Badge => this with { Badge = trait },
        _ => this with { Habit = trait },
    };
}
