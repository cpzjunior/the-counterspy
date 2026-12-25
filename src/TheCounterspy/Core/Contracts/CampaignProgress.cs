using System;
using System.Collections.Generic;
using System.Linq;

namespace TheCounterspy.Core.Contracts;

/// <summary>The best a player has done on one contract.</summary>
public sealed class ContractRecord
{
    /// <summary>Most stars earned in a single mission (0 to 3).</summary>
    public int Stars { get; set; }

    /// <summary>Fastest completed mission in seconds; 0 if never completed.</summary>
    public float BestSeconds { get; set; }

    /// <summary>Missions completed.</summary>
    public int Completed { get; set; }

    /// <summary>Missions started and finished in any way.</summary>
    public int Attempts { get; set; }
}

/// <summary>What a finished mission changed in the campaign.</summary>
/// <param name="NewStars">Stars added to the total.</param>
/// <param name="NewBestTime">True if it was the fastest so far.</param>
/// <param name="Unlocked">Contracts opened by the new stars.</param>
public sealed record CampaignUpdate(int NewStars, bool NewBestTime, IReadOnlyList<ContractId> Unlocked);

/// <summary>
/// The campaign progress, saved as JSON. Contracts open by the total of stars, so a player
/// stuck on one can go back and polish an earlier one instead.
/// </summary>
public sealed class CampaignProgress
{
    /// <summary>Records per contract; a missing entry means never played.</summary>
    public Dictionary<ContractId, ContractRecord> Records { get; set; } = new();

    /// <summary>Contracts whose briefing was already read.</summary>
    public List<ContractId> SeenBriefings { get; set; } = new();

    /// <summary>Sum of the best stars of every contract.</summary>
    public int TotalStars => Records.Values.Sum(record => record.Stars);

    /// <summary>Record of a contract (an empty one if never played).</summary>
    /// <param name="contract">Which contract.</param>
    public ContractRecord RecordOf(ContractId contract) => Records.TryGetValue(contract, out var record) ? record : new ContractRecord();

    /// <summary>True if the contract can be played.</summary>
    /// <param name="contract">Which contract.</param>
    public bool IsUnlocked(ContractId contract) => TotalStars >= ContractCatalog.Get(contract).StarsToUnlock;

    /// <summary>Stores the result of a mission and reports what changed.</summary>
    /// <param name="contract">Contract played.</param>
    /// <param name="result">How it went.</param>
    public CampaignUpdate Record(ContractId contract, MissionResult result)
    {
        var locked = ContractCatalog.All.Select(definition => definition.Id).Where(id => !IsUnlocked(id)).ToList();
        if (!Records.TryGetValue(contract, out var record))
        {
            record = new ContractRecord();
            Records[contract] = record;
        }

        record.Attempts++;
        var newStars = Math.Max(0, result.Stars - record.Stars);
        record.Stars += newStars;
        var newBest = false;
        if (result.IsCompleted)
        {
            record.Completed++;
            newBest = record.BestSeconds <= 0f || result.Seconds < record.BestSeconds;
            record.BestSeconds = newBest ? result.Seconds : record.BestSeconds;
        }

        return new CampaignUpdate(newStars, newBest, locked.Where(IsUnlocked).ToList());
    }

    /// <summary>Fixes values that may have been hand-edited or saved by an older version.</summary>
    public void Sanitize()
    {
        Records = (Records ?? new Dictionary<ContractId, ContractRecord>())
            .Where(pair => Enum.IsDefined(pair.Key) && pair.Value is not null)
            .ToDictionary(pair => pair.Key, pair => pair.Value);

        foreach (var record in Records.Values)
        {
            record.Stars = Math.Clamp(record.Stars, 0, MissionResult.MaxStars);
            record.BestSeconds = float.IsFinite(record.BestSeconds) ? MathF.Max(0f, record.BestSeconds) : 0f;
            record.Completed = Math.Max(0, record.Completed);
            record.Attempts = Math.Max(record.Completed, record.Attempts);
        }

        SeenBriefings = (SeenBriefings ?? new List<ContractId>()).Where(contract => Enum.IsDefined(contract)).Distinct().ToList();
    }
}
