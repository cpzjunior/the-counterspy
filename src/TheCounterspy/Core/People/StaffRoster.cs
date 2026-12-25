using System;
using System.Collections.Generic;
using System.Linq;

namespace TheCounterspy.Core.People;

/// <summary>Draws the people who work in a building: a name and a look for each.</summary>
public static class StaffRoster
{
    /// <summary>First names, easy to tell apart in every language of the game.</summary>
    private static readonly string[] Names =
    {
        "Ana", "Bruno", "Clara", "Diego", "Emma", "Felix", "Greta", "Hugo",
        "Irene", "Jonas", "Lara", "Marco", "Nina", "Oscar", "Paula", "Tom",
    };

    /// <summary>Most people a building can have, so that no name repeats.</summary>
    public static int MaxStaff => Names.Length;

    /// <summary>Draws a team.</summary>
    /// <param name="count">Number of people.</param>
    /// <param name="random">Seeded randomness.</param>
    public static IReadOnlyList<(string Name, TraitSet Traits)> Draw(int count, Random random) =>
        Shuffled(Names, random).Take(count).Select(name => (name, RandomTraits(random))).ToArray();

    /// <summary>Fisher-Yates shuffle into a new list.</summary>
    /// <typeparam name="T">Type of the items.</typeparam>
    /// <param name="items">What to shuffle.</param>
    /// <param name="random">Seeded randomness.</param>
    internal static List<T> Shuffled<T>(IEnumerable<T> items, Random random)
    {
        var list = items.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }

        return list;
    }

    private static TraitSet RandomTraits(Random random) => new(
        RandomValue(TraitKind.Hair, random),
        RandomValue(TraitKind.Accessory, random),
        RandomValue(TraitKind.Badge, random),
        RandomValue(TraitKind.Habit, random));

    private static Trait RandomValue(TraitKind kind, Random random) =>
        TraitCatalog.ValuesOf(kind)[random.Next(TraitCatalog.ValuesPerKind)];
}
