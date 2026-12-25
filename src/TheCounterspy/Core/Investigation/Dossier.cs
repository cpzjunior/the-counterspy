using System.Collections.Generic;
using System.Linq;
using TheCounterspy.Core.People;

namespace TheCounterspy.Core.Investigation;

/// <summary>What the dossier says about a suspect.</summary>
public enum SuspectStatus
{
    /// <summary>Not observed yet: nothing is known.</summary>
    Unknown,

    /// <summary>Fits every clue so far.</summary>
    Suspect,

    /// <summary>The evidence rules them out.</summary>
    Cleared,
}

/// <summary>
/// What the agent has learned: clues found and suspects observed. It only crosses out who the
/// evidence rules out; the accusation is the player's decision.
/// </summary>
public sealed class Dossier
{
    private readonly CaseFile _case;
    private readonly bool[] _observed;
    private readonly List<Trait> _found = new();

    /// <summary>Opens an empty dossier.</summary>
    /// <param name="caseFile">The case being investigated.</param>
    public Dossier(CaseFile caseFile)
    {
        _case = caseFile;
        _observed = new bool[caseFile.Suspects.Count];
    }

    /// <summary>What the found clues say, in the order they were found.</summary>
    public IReadOnlyList<Trait> Found => _found;

    /// <summary>Clues in the whole building.</summary>
    public int TotalClues => _case.Clues.Count;

    /// <summary>How many of the clues lie.</summary>
    public int PlantedClues => _case.PlantedClues;

    /// <summary>True once every clue was found.</summary>
    public bool HasAllClues => _found.Count == TotalClues;

    /// <summary>Files a clue.</summary>
    /// <param name="clue">The clue.</param>
    public void Add(Clue clue) => _found.Add(clue.Trait);

    /// <summary>Writes down the traits of a suspect seen up close.</summary>
    /// <param name="index">Which suspect.</param>
    public void Observe(int index) => _observed[index] = true;

    /// <summary>True if a suspect was already observed.</summary>
    /// <param name="index">Which suspect.</param>
    public bool IsObserved(int index) => _observed[index];

    /// <summary>What is known about a suspect.</summary>
    /// <param name="index">Which suspect.</param>
    public SuspectStatus StatusOf(int index)
    {
        if (!_observed[index])
        {
            return SuspectStatus.Unknown;
        }

        return CaseFile.Fits(_case.Suspects[index], _found, _case.PlantedClues) ? SuspectStatus.Suspect : SuspectStatus.Cleared;
    }

    /// <summary>
    /// The only suspect left, or null while more than one is possible. A suspect who was never
    /// observed counts as possible.
    /// </summary>
    public int? OnlySuspectLeft
    {
        get
        {
            var possible = Enumerable.Range(0, _observed.Length).Where(index => StatusOf(index) != SuspectStatus.Cleared).ToArray();
            return possible.Length == 1 ? possible[0] : null;
        }
    }
}
