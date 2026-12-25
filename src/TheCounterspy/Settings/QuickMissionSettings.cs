using System;
using TheCounterspy.Core;
using TheCounterspy.Core.Contracts;
using TheCounterspy.Core.People;

namespace TheCounterspy.Settings;

/// <summary>How sharp the guards are in a quick mission.</summary>
public enum GuardLevel
{
    /// <summary>Rookies who take their time.</summary>
    Relaxed,

    /// <summary>As in the campaign.</summary>
    Normal,

    /// <summary>Veterans who trust nobody.</summary>
    Alert,
}

/// <summary>
/// Choices of the quick mission screen. They only affect quick missions: contracts keep their
/// own rules, otherwise the stars could be earned the easy way.
/// </summary>
public sealed class QuickMissionSettings
{
    /// <summary>Building to infiltrate (only unlocked contracts can be picked on screen).</summary>
    public ContractId Contract { get; set; } = ContractId.Startup;

    /// <summary>How sharp the guards are.</summary>
    public GuardLevel Guards { get; set; } = GuardLevel.Normal;

    /// <summary>Fewest papers of a quick mission.</summary>
    public const int MinPapers = 2;

    /// <summary>Most papers of a quick mission.</summary>
    public const int MaxPapers = 4;

    /// <summary>Papers to steal.</summary>
    public int Papers { get; set; } = 3;

    /// <summary>True to turn the lights off.</summary>
    public bool IsDark { get; set; }

    /// <summary>Turns the menu choices into the numbers the mission understands.</summary>
    /// <param name="contract">The chosen contract.</param>
    public MissionRules ToRules(ContractDefinition contract)
    {
        var rules = contract.Rules;
        return rules with
        {
            Papers = Papers,
            IsDark = IsDark,
            GuardKind = Guards switch
            {
                GuardLevel.Relaxed => GuardKind.Rookie,
                GuardLevel.Alert => GuardKind.Veteran,
                _ => rules.GuardKind,
            },
            SuspicionFactor = rules.SuspicionFactor * Guards switch
            {
                GuardLevel.Relaxed => 0.7f,
                GuardLevel.Alert => 1.25f,
                _ => 1f,
            },
        };
    }

    /// <summary>Brings every value back into its valid range.</summary>
    public void Sanitize()
    {
        Contract = Enum.IsDefined(Contract) ? Contract : ContractId.Startup;
        Guards = Enum.IsDefined(Guards) ? Guards : GuardLevel.Normal;
        Papers = Math.Clamp(Papers, MinPapers, MaxPapers);
    }
}
