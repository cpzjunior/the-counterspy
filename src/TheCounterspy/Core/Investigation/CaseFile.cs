using System;
using System.Collections.Generic;
using System.Linq;
using TheCounterspy.Core.People;

namespace TheCounterspy.Core.Investigation;

/// <summary>
/// The mystery of one mission: who the suspects are, who the spy is and which clues point to
/// them. Generated from a seed, and always solvable: with every clue in hand, exactly one
/// suspect fits.
/// </summary>
/// <remarks>
/// The rule of the dossier is a single number. With no planted evidence, a suspect is cleared
/// by one contradiction. With one planted clue, the spy also contradicts one clue (the lie), so
/// a suspect is only cleared by two. In general: cleared when contradictions &gt; planted clues.
/// </remarks>
public sealed class CaseFile
{
    /// <summary>Fewest suspects of a case.</summary>
    public const int MinSuspects = 4;

    /// <summary>Most suspects of a case.</summary>
    public const int MaxSuspects = 8;

    private const int MaxAttempts = 10_000;

    /// <summary>First names for suspects, easy to tell apart in every language of the game.</summary>
    private static readonly string[] Names =
    {
        "Ana", "Bruno", "Clara", "Diego", "Emma", "Felix", "Greta", "Hugo",
        "Irene", "Jonas", "Lara", "Marco", "Nina", "Oscar", "Paula", "Tom",
    };

    private CaseFile(IReadOnlyList<string> suspectNames, IReadOnlyList<TraitSet> suspects, int spyIndex, IReadOnlyList<Clue> clues)
    {
        SuspectNames = suspectNames;
        Suspects = suspects;
        SpyIndex = spyIndex;
        Clues = clues;
        PlantedClues = clues.Count(clue => clue.IsPlanted);
    }

    /// <summary>Names, in the same order as <see cref="Suspects"/>.</summary>
    public IReadOnlyList<string> SuspectNames { get; }

    /// <summary>Traits of every suspect.</summary>
    public IReadOnlyList<TraitSet> Suspects { get; }

    /// <summary>Which suspect is the spy.</summary>
    public int SpyIndex { get; }

    /// <summary>Every clue hidden in the building.</summary>
    public IReadOnlyList<Clue> Clues { get; }

    /// <summary>How many clues lie. The player knows the number, but not which.</summary>
    public int PlantedClues { get; }

    /// <summary>True if a person still fits the evidence.</summary>
    /// <param name="person">The suspect's traits.</param>
    /// <param name="found">Clues found so far.</param>
    /// <param name="plantedClues">How many clues of the case lie.</param>
    public static bool Fits(TraitSet person, IEnumerable<Trait> found, int plantedClues) =>
        found.Count(trait => person[TraitCatalog.KindOf(trait)] != trait) <= plantedClues;

    /// <summary>Writes a case.</summary>
    /// <param name="suspects">Number of suspects.</param>
    /// <param name="trueClues">Honest clues, at most one per kind of trait.</param>
    /// <param name="plantedClues">Planted clues: 0 or 1.</param>
    /// <param name="random">Seeded randomness.</param>
    public static CaseFile Create(int suspects, int trueClues, int plantedClues, Random random)
    {
        if (suspects is < MinSuspects or > MaxSuspects || trueClues is < 1 or > 4 || plantedClues is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(suspects), $"Unsupported case: {suspects} suspects, {trueClues}+{plantedClues} clues.");
        }

        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var spy = RandomTraits(random);
            var kinds = Shuffled(TraitCatalog.Kinds, random).Take(trueClues).ToArray();
            var clues = kinds.Select(kind => new Clue(spy[kind], false)).ToList();
            for (var i = 0; i < plantedClues; i++)
            {
                // The lie contradicts an honest clue: two clues about the same trait cannot both be
                // right, which is how the player notices that evidence was planted.
                clues.Add(new Clue(OtherValue(spy[kinds[i]], random), true));
            }

            // One decoy per honest clue differs from the spy only in that trait, so every clue
            // matters: skip one, and somebody innocent still fits.
            var people = new List<TraitSet> { spy };
            for (var i = 0; people.Count < suspects; i++)
            {
                people.Add(i < trueClues
                    ? spy.With(OtherValue(spy[kinds[i]], random))
                    : RandomTraits(random));
            }

            var evidence = clues.Select(clue => clue.Trait).ToArray();
            if (people.Count(person => Fits(person, evidence, plantedClues)) != 1 || people.Distinct().Count() != people.Count)
            {
                continue;
            }

            var shuffled = Shuffled(people, random);
            return new CaseFile(
                Shuffled(Names, random).Take(suspects).ToArray(),
                shuffled,
                shuffled.IndexOf(spy),
                Shuffled(clues, random));
        }

        throw new InvalidOperationException("Could not write a solvable case.");
    }

    private static TraitSet RandomTraits(Random random) => new(
        RandomValue(TraitKind.Hair, random),
        RandomValue(TraitKind.Accessory, random),
        RandomValue(TraitKind.Badge, random),
        RandomValue(TraitKind.Habit, random));

    private static Trait RandomValue(TraitKind kind, Random random) =>
        TraitCatalog.ValuesOf(kind)[random.Next(TraitCatalog.ValuesPerKind)];

    private static Trait OtherValue(Trait trait, Random random)
    {
        var others = TraitCatalog.ValuesOf(TraitCatalog.KindOf(trait)).Where(value => value != trait).ToArray();
        return others[random.Next(others.Length)];
    }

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
}
